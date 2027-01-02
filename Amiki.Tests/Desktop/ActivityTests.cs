using Amiki.Contracts.Desktop;
using Amiki.Desktop;
using Amiki.Desktop.Activity;
using Amiki.Desktop.Settings;
using Microsoft.Extensions.Logging.Abstractions;
using Subject = Amiki.Desktop.Activity.Subject; // grades have a Subject too

namespace Amiki.Tests.Desktop;

/// <summary>Counting, sorting and adding up, with a pretend screen and a pretend Chrome history.</summary>
public sealed class ActivityTests : IDisposable
{
    private static readonly DateOnly Today = new(2027, 1, 2);

    private readonly string _root = Path.Combine(Path.GetTempPath(), $"amiki-activity-{Guid.NewGuid():N}");
    private readonly WallClock _clock = new(new DateTime(2027, 1, 2, 10, 0, 0));
    private readonly FakeScreen _screen = new();
    private readonly FakeHistory _history = new();
    private readonly ActivityLog _log;
    private readonly ActivityChoicesFile _choices;
    private readonly ActivityRecorder _recorder;
    private readonly ActivityReports _reports;
    private readonly HistoryImport _import;

    public ActivityTests()
    {
        var settings = new DesktopSettingsFile(Path.Combine(_root, "settings.json"));
        var pages = new WebPages(new DesktopOptions(new Uri("https://amiki.example"), _root));
        _log = new(settings);
        _choices = new(settings);
        _recorder = new(_screen, _history, pages, _log, _choices, _clock, NullLogger<ActivityRecorder>.Instance);
        _reports = new(_log, _choices);
        _import = new(_history, pages, _log, _choices, _clock);
        _choices.Change(c => c with { On = true });
        _recorder.Look();
    }

    public void Dispose()
    {
        if (Directory.Exists(_root)) Directory.Delete(_root, recursive: true);
    }

    [Fact]
    public void Nothing_is_recorded_until_its_turned_on()
    {
        Assert.False(ActivityChoices.None.On);
        _choices.Change(c => c with { On = false });
        _screen.Show("code.exe");

        Use(60);

        Assert.Empty(Report().Items);
    }

    [Fact]
    public void Apps_are_counted_without_their_window_titles()
    {
        _screen.Show("vlc.exe", title: "my secret file.mp4 - VLC");

        Use(60);

        var item = Assert.Single(Report().Items);
        Assert.Equal(("app:vlc.exe", 60), (item.Key, item.Time.Total));
        Assert.Empty(item.Pages);
        Assert.DoesNotContain("secret", Saved());
    }

    [Fact]
    public void Chrome_time_goes_to_the_site_and_its_page()
    {
        _history.Pages["Lecture 4 - YouTube"] = "https://www.youtube.com/watch?v=1";
        _screen.ShowChrome("(3) Lecture 4 - YouTube");

        Use(60);

        var item = Assert.Single(Report().Items);
        Assert.Equal("site:youtube.com", item.Key);
        Assert.Equal(new PageTime("Lecture 4 - YouTube", 60, ActivityKind.Unsorted), Assert.Single(item.Pages));
    }

    [Fact]
    public void Incognito_is_one_entry_that_says_nothing_else()
    {
        // Even when the same page is in the normal history.
        _history.Pages["Something private"] = "https://private.example";
        _screen.ShowChrome("Something private", incognito: true);

        Use(60);

        var item = Assert.Single(Report().Items);
        Assert.Equal(("incognito", "🙈 Incognito", 60), (item.Key, item.Name, item.Time.Total));
        Assert.Empty(item.Pages);
        Assert.DoesNotContain("rivate", Saved());
    }

    [Fact]
    public void A_page_waits_for_chrome_to_write_it_down_then_counts_as_unknown_without_its_title()
    {
        _screen.ShowChrome("Not in history");

        Use(60);
        Assert.Empty(Report().Items);

        Use(180);
        var item = Assert.Single(Report().Items);
        Assert.Equal(("chrome", 240), (item.Key, item.Time.Total));
        Assert.DoesNotContain("Not in history", Saved());
    }

    [Fact]
    public void Amikis_own_page_titles_arent_kept()
    {
        _history.Pages["Diary · Amiki"] = "https://amiki.example/diary";
        _screen.ShowChrome("Diary · Amiki");

        Use(60);

        Assert.Equal("site:amiki.example", Assert.Single(Report().Items).Key);
        Assert.DoesNotContain("Diary", Saved());
    }

    [Theory]
    [InlineData(2, false, true)]
    [InlineData(4, false, false)]
    [InlineData(40, true, true)]
    [InlineData(121, true, false)]
    public void Stepping_away_stops_the_count_unless_a_video_plays(int idleMinutes, bool playing, bool counts)
    {
        _screen.Show("vlc.exe", idle: TimeSpan.FromMinutes(idleMinutes), keptOn: playing);

        Use(60);

        Assert.Equal(counts, Report().Items.Count == 1);
    }

    [Fact]
    public void Sleeping_pcs_dont_count()
    {
        _screen.Show("code.exe");
        _clock.Advance(TimeSpan.FromHours(8));
        _recorder.Look();

        Assert.Equal(5, Report().Items.Single().Time.Total);
    }

    [Fact]
    public void Time_past_midnight_belongs_to_the_next_day()
    {
        _clock.Advance(TimeSpan.FromHours(13) + TimeSpan.FromMinutes(59) + TimeSpan.FromSeconds(30));
        _recorder.Look();
        _screen.Show("code.exe");

        Use(60);

        var days = _reports.Between(Today, Today.AddDays(1)).Days;
        Assert.Equal([25, 35], days.Select(d => d.Time.Total));
    }

    [Fact]
    public void Sorting_changes_the_past_too_and_a_pages_own_rule_goes_first()
    {
        _history.Pages["Calculus lecture"] = _history.Pages["Funny cats"] = "https://youtube.com/watch";
        _screen.ShowChrome("Calculus lecture");
        Use(60);
        _screen.ShowChrome("Funny cats");
        Use(30);

        _choices.Change(c => c.Sort("site:youtube.com", ActivityKind.Brainrot).Sort(new PageRule("site:youtube.com", "LECTURE", ActivityKind.Productive)));

        var report = Report();
        Assert.Equal(new ActivityTime(Productive: 60, Brainrot: 30), report.Days.Single().Time);
        Assert.Equal(67, report.Days.Single().Time.ProductivePercent);
        Assert.Equal(ActivityKind.Brainrot, report.Items.Single().Kind);

        _choices.Change(c => c.Sort(new PageRule("site:youtube.com", "lecture", ActivityKind.Unsorted)));
        Assert.Equal(new ActivityTime(Brainrot: 90), Report().Days.Single().Time);
    }

    [Fact]
    public void The_percentage_ignores_neutral_and_unsorted_time()
    {
        Assert.Equal(75, new ActivityTime(Productive: 30, Neutral: 500, Brainrot: 10, Unsorted: 900).ProductivePercent);
        Assert.Null(new ActivityTime(Neutral: 5, Unsorted: 5).ProductivePercent);
    }

    [Fact]
    public void Something_never_recorded_stays_out()
    {
        _choices.Change(c => c.Record(new("app:game.exe", "Game"), never: true));
        _screen.Show("Game.exe");
        Use(60);
        Assert.Empty(Report().Items);

        _choices.Change(c => c.Record(new("app:game.exe", "Game"), never: false));
        Use(60);
        Assert.Single(Report().Items);
    }

    [Fact]
    public void Choices_survive_a_restart()
    {
        _choices.Change(c => c.Sort("app:code.exe", ActivityKind.Productive).Sort(new PageRule("site:a.com", "x", ActivityKind.Neutral)).Record(new("app:b.exe", "B"), never: true));

        var again = new ActivityChoicesFile(new DesktopSettingsFile(Path.Combine(_root, "settings.json"))).Current;

        Assert.True(again.On);
        Assert.Equal(ActivityKind.Productive, again.KindOf("app:code.exe"));
        Assert.Equal(ActivityKind.Neutral, again.KindOf("site:a.com", "an X here"));
        Assert.False(again.Records(Subject.App("B.exe", "B")));
    }

    [Fact]
    public void Older_days_are_deleted()
    {
        _log.Add([new(Today.AddDays(-91), Subject.Incognito, null, 60), new(Today.AddDays(-90), Subject.Incognito, null, 60)]);

        _recorder.Save();

        Assert.Empty(_log.Read(Today.AddDays(-91)).Items);
        Assert.Single(_log.Read(Today.AddDays(-90)).Items);
    }

    [Fact]
    public void Chromes_history_fills_earlier_days_once()
    {
        var yesterday = new DateTimeOffset(2027, 1, 1, 20, 0, 0, TimeSpan.FromHours(8));
        _history.Made.AddRange(
        [
            new("https://a.com/", "A", yesterday, TimeSpan.FromHours(3)),                         // open long, but the next page came after 2 minutes
            new("https://b.com/", "B", yesterday.AddMinutes(2), TimeSpan.FromSeconds(30)),        // closed after 30 seconds
            new("https://c.com/", "C", yesterday.AddMinutes(60), TimeSpan.Zero),                  // never more than 10 minutes
            new("https://d.com/", "D", yesterday.AddHours(13), TimeSpan.FromMinutes(5)),          // today: Amy counts that herself
        ]);

        _import.Run();
        _import.Run();

        var report = _reports.Between(Today.AddDays(-1), Today);
        Assert.Equal([("c.com", 600), ("a.com", 120), ("b.com", 30)], report.Items.Select(i => (i.Name, i.Time.Total)));
        Assert.Equal([true, false], report.Days.Select(d => d.Rough));
    }

    [Fact]
    public void The_summary_for_amiki_has_names_and_minutes_but_no_titles()
    {
        _log.Add(
        [
            new(Today, new("site:youtube.com", "youtube.com"), "Private title", 3600), new(Today, new("site:youtube.com", "youtube.com"), "Lecture", 1800),
            new(Today, Subject.Incognito, null, 600), new(Today, Subject.App("x.exe", "Blink"), null, 10),
            new(Today.AddDays(-30), Subject.Incognito, null, 600),
        ]);
        _choices.Change(c => c.Sort("site:youtube.com", ActivityKind.Brainrot).Sort(new PageRule("site:youtube.com", "lecture", ActivityKind.Productive)));

        var day = Assert.Single(_reports.Summary(Today));

        Assert.Equal([new("youtube.com", 30, 0, 60, 0), new("🙈 Incognito", 0, 0, 0, 10)], day.Items);
        Assert.DoesNotContain("rivate", System.Text.Json.JsonSerializer.Serialize(day));
    }

    [Fact]
    public void The_smallest_ones_of_a_busy_day_are_added_up()
    {
        _log.Add(Enumerable.Range(1, 35).Select(i => new RecordedTime(Today, Subject.App($"{i}.exe", $"App {i}"), null, i * 60)));

        var items = Assert.Single(_reports.Summary(Today)).Items;

        Assert.Equal(SharedActivity.MaxItems + 1, items.Count);
        Assert.Equal(new SharedItem("Everything else", 0, 0, 0, 1 + 2 + 3 + 4 + 5), items[^1]);
    }

    [Theory]
    [InlineData("https://www.youtube.com/watch?v=1", "site:youtube.com")]
    [InlineData("https://m.youtube.com/watch?v=1", "site:youtube.com")]
    [InlineData("https://www.youtube.com/shorts/abc", "site:youtube.com/shorts")]
    [InlineData("https://docs.google.com/document", "site:docs.google.com")]
    [InlineData("https://m.com/", "site:m.com")]
    [InlineData("http://localhost:5000/x", "site:localhost")]
    [InlineData("chrome://settings", null)]
    [InlineData("file:///C:/secret/a.pdf", null)]
    [InlineData("not an address", null)]
    public void Addresses_become_sites(string address, string? key) => Assert.Equal(key, Subject.Site(address)?.Key);

    [Theory]
    [InlineData("(3) Inbox - Google Chrome", "Inbox")]
    [InlineData("(99+) Feed", "Feed")]
    [InlineData("(Un)related - Google Chrome", "(Un)related")]
    public void Titles_are_cleaned(string title, string clean) => Assert.Equal(clean, PageTitle.Clean(title));

    private void Use(int seconds)
    {
        for (var i = 0; i < seconds; i += 5)
        {
            _clock.Advance(ActivityRecorder.Every);
            _recorder.Look();
        }
        _recorder.Save();
    }

    private ActivityReport Report()
    {
        _recorder.Save();
        return _reports.Between(Today, Today);
    }

    private string Saved() => string.Concat(Directory.EnumerateFiles(_root, "*", SearchOption.AllDirectories).Select(f => File.ReadAllText(f)));
}
