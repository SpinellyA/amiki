using Microsoft.Data.Sqlite;

namespace Amiki.Desktop.Activity;

/// <summary>
/// Reads the history Chrome keeps on this PC, for every profile. Only reads: no copy is made and
/// nothing in it is changed.
/// </summary>
/// <param name="folder">Chrome's "User Data" folder.</param>
public sealed class ChromeHistory(string folder, ILogger<ChromeHistory> log) : IBrowserHistory
{
    private const int Recent = 5000;

    public static string DefaultFolder => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Google", "Chrome", "User Data");

    public IReadOnlyDictionary<string, string> RecentPages()
    {
        var pages = new Dictionary<string, string>();
        var rows = Read(
            $"SELECT title, url, last_visit_time FROM urls WHERE title <> '' ORDER BY last_visit_time DESC LIMIT {Recent}", 0,
            row => (Title: row.GetString(0), Address: row.GetString(1), At: row.GetInt64(2)));
        foreach (var row in rows.OrderByDescending(r => r.At)) pages.TryAdd(PageTitle.Clean(row.Title), row.Address);
        return pages;
    }

    // 0x20000000 is the page a chain of redirects ended on. Kinds 3 and 4 are frames inside a page.
    // A visit with an originator was synced from another device.
    public IReadOnlyList<PageVisit> Visits(DateTimeOffset since) => Read(
        """
        SELECT u.url, u.title, v.visit_time, v.visit_duration
        FROM visits v JOIN urls u ON u.id = v.url
        WHERE v.visit_time >= $since
          AND (v.transition & 0x20000000) <> 0
          AND (v.transition & 0xFF) NOT IN (3, 4)
          AND COALESCE(v.originator_cache_guid, '') = ''
        """, ToChrome(since),
        row => new PageVisit(row.GetString(0), row.GetString(1), FromChrome(row.GetInt64(2)), TimeSpan.FromMicroseconds(row.GetInt64(3))))
        .OrderBy(v => v.At).ToList();

    private List<T> Read<T>(string question, long since, Func<SqliteDataReader, T> row)
    {
        var all = new List<T>();
        if (!Directory.Exists(folder)) return all;
        foreach (var profile in Directory.EnumerateDirectories(folder))
        {
            var file = Path.Combine(profile, "History");
            if (!File.Exists(file)) continue;
            try { all.AddRange(ReadFile(file, question, since, row)); }
            // Chrome can be writing at this very moment; the next time works.
            catch (SqliteException ex) { log.LogDebug(ex, "Chrome's history couldn't be read"); }
        }
        return all;
    }

    private static List<T> ReadFile<T>(string file, string question, long since, Func<SqliteDataReader, T> row)
    {
        // "immutable" reads past the lock Chrome holds all the time it runs.
        using var history = new SqliteConnection($"Data Source={new Uri(file).AbsoluteUri}?immutable=1;Mode=ReadOnly;Pooling=False");
        history.Open();
        using var command = history.CreateCommand();
        command.CommandText = question;
        command.Parameters.AddWithValue("$since", since);
        using var reader = command.ExecuteReader();
        var rows = new List<T>();
        while (reader.Read()) rows.Add(row(reader));
        return rows;
    }

    // Chrome counts in millionths of a second from the year 1601, Windows in ten-millionths.
    private static DateTimeOffset FromChrome(long time) => DateTimeOffset.FromFileTime(time * 10);

    private static long ToChrome(DateTimeOffset time) => time.ToFileTime() / 10;
}
