using Amiki.Desktop.Activity;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Logging.Abstractions;

namespace Amiki.Tests.Desktop;

/// <summary>Reads a made-up history file with the same tables Chrome uses.</summary>
public sealed class ChromeHistoryTests : IDisposable
{
    private static readonly DateTimeOffset Noon = new(2027, 1, 1, 12, 0, 0, TimeSpan.Zero);

    // A space and a # in the path, which an address has to escape.
    private readonly string _root = Path.Combine(Path.GetTempPath(), $"amiki chrome #{Guid.NewGuid():N}");
    private readonly SqliteConnection _chrome;

    public ChromeHistoryTests()
    {
        Directory.CreateDirectory(Path.Combine(_root, "Default"));
        Directory.CreateDirectory(Path.Combine(_root, "Crashpad"));
        _chrome = new SqliteConnection($"Data Source={Path.Combine(_root, "Default", "History")};Pooling=False");
        _chrome.Open();
        Run("""
            CREATE TABLE urls(id INTEGER PRIMARY KEY, url TEXT, title TEXT, last_visit_time INTEGER);
            CREATE TABLE visits(id INTEGER PRIMARY KEY, url INTEGER, visit_time INTEGER, transition INTEGER, visit_duration INTEGER, originator_cache_guid TEXT);
            """);
    }

    public void Dispose()
    {
        _chrome.Dispose();
        Directory.Delete(_root, recursive: true);
    }

    [Fact]
    public void The_latest_page_with_a_title_wins()
    {
        Page(1, "https://old.example", "Home", Noon);
        Page(2, "https://new.example", "(2) Home", Noon.AddHours(1));
        Page(3, "https://untitled.example", "", Noon);

        Assert.Equal([new("Home", "https://new.example")], History().RecentPages());
    }

    [Fact]
    public void Its_read_while_chrome_has_it_locked()
    {
        Page(1, "https://a.example", "A", Noon);
        Run("PRAGMA locking_mode=EXCLUSIVE; BEGIN EXCLUSIVE;");

        Assert.Single(History().RecentPages());
    }

    [Fact]
    public void Only_real_visits_made_on_this_pc_are_listed()
    {
        Page(1, "https://a.example", "A", Noon);
        Visit(1, Noon, transition: 0x30000000, seconds: 90);
        Visit(1, Noon.AddMinutes(1), transition: 0x10000000);                  // on the way to another page
        Visit(1, Noon.AddMinutes(2), transition: 0x30000003);                  // a frame inside a page
        Visit(1, Noon.AddMinutes(3), transition: 0x30000000, from: "phone");
        Visit(1, Noon.AddDays(-5), transition: 0x30000000);

        Assert.Equal([new PageVisit("https://a.example", "A", Noon, TimeSpan.FromSeconds(90))], History().Visits(Noon.AddDays(-1)));
    }

    [Fact]
    public void No_chrome_means_no_history()
    {
        var none = new ChromeHistory(Path.Combine(_root, "nowhere"), NullLogger<ChromeHistory>.Instance);

        Assert.Empty(none.RecentPages());
        Assert.Empty(none.Visits(Noon));
    }

    private ChromeHistory History() => new(_root, NullLogger<ChromeHistory>.Instance);

    private void Page(int id, string address, string title, DateTimeOffset at) =>
        Run($"INSERT INTO urls VALUES ({id}, '{address}', '{title}', {at.ToFileTime() / 10})");

    private void Visit(int page, DateTimeOffset at, long transition, int seconds = 0, string from = "") =>
        Run($"INSERT INTO visits(url, visit_time, transition, visit_duration, originator_cache_guid) VALUES ({page}, {at.ToFileTime() / 10}, {transition}, {seconds * 1_000_000L}, '{from}')");

    private void Run(string command)
    {
        using var sql = _chrome.CreateCommand();
        sql.CommandText = command;
        sql.ExecuteNonQuery();
    }
}
