namespace Amiki.Desktop.Activity;

/// <summary>
/// Looks at the screen every few seconds and adds up the time. Apps are saved by name only, never
/// their window titles, because those can be names of your files.
/// </summary>
public sealed class ActivityRecorder(
    IScreen screen, IBrowserHistory history, WebPages pages, ActivityLog log, ActivityChoicesFile choices,
    TimeProvider clock, ILogger<ActivityRecorder> logger) : BackgroundService
{
    public static readonly TimeSpan Every = TimeSpan.FromSeconds(5);

    /// <summary>How long a page may be missing from Chrome's history before its site counts as unknown.</summary>
    public static readonly TimeSpan GiveUpAfter = TimeSpan.FromMinutes(3);

    private const int LooksPerSave = 12;

    private readonly Lock _lock = new();
    private readonly Dictionary<(DateOnly Day, Subject Subject), double> _known = [];
    private readonly Dictionary<(DateOnly Day, string Title), WaitingPage> _waiting = [];
    private DateTimeOffset? _lastLook;

    protected override async Task ExecuteAsync(CancellationToken stopping)
    {
        using var timer = new PeriodicTimer(Every, clock);
        for (var looks = 1; await timer.WaitForNextTickAsync(stopping); looks++)
        {
            // One bad moment, like a full disk, shouldn't end the counting for good.
            try
            {
                Look();
                if (looks % LooksPerSave == 0) Save();
            }
            catch (Exception ex) when (ex is not OperationCanceledException) { logger.LogWarning(ex, "Activity wasn't recorded this time"); }
        }
    }

    public override async Task StopAsync(CancellationToken ct)
    {
        await base.StopAsync(ct);
        Save(last: true);
    }

    /// <summary>Counts the time since the last look for what's in front now.</summary>
    public void Look()
    {
        lock (_lock)
        {
            var now = clock.GetLocalNow();
            var passed = now - (_lastLook ?? now);
            _lastLook = now;
            // Longer means the PC was asleep.
            if (passed > 2 * Every) passed = Every;
            if (passed <= TimeSpan.Zero || !choices.Current.On || screen.Look() is not { Away: false } moment) return;

            var today = DateOnly.FromDateTime(now.DateTime);
            if (moment.IsChrome && !moment.Incognito)
            {
                var page = (today, PageTitle.Clean(moment.Title));
                if (!_waiting.TryGetValue(page, out var waiting)) _waiting[page] = waiting = new(now);
                waiting.Seconds += passed.TotalSeconds;
                return;
            }

            var subject = (today, moment.Incognito ? Subject.Incognito : Subject.App(moment.Program, moment.Name));
            _known[subject] = _known.GetValueOrDefault(subject) + passed.TotalSeconds;
        }
    }

    /// <param name="last">Nothing can wait any longer: Amy is stopping.</param>
    public void Save(bool last = false)
    {
        lock (_lock)
        {
            log.DeleteOld(DateOnly.FromDateTime(clock.GetLocalNow().DateTime));
            var times = _known.Select(k => new RecordedTime(k.Key.Day, k.Key.Subject, null, k.Value)).ToList();
            _known.Clear();
            times.AddRange(FoundPages(last));
            var current = choices.Current;
            log.Add(times.Where(t => current.Records(t.Subject)));
        }
    }

    /// <summary>Drops what isn't saved yet.</summary>
    public void Forget()
    {
        lock (_lock)
        {
            _known.Clear();
            _waiting.Clear();
        }
    }

    private List<RecordedTime> FoundPages(bool last)
    {
        var found = new List<RecordedTime>();
        if (_waiting.Count == 0) return found;
        var recent = history.RecentPages();
        foreach (var (page, waiting) in _waiting.ToList())
        {
            if (recent.TryGetValue(page.Title, out var address))
            {
                var (subject, title) = pages.Keep(address, page.Title);
                found.Add(new(page.Day, subject, title, waiting.Seconds));
            }
            else if (last || clock.GetLocalNow() - waiting.Since >= GiveUpAfter)
                found.Add(new(page.Day, Subject.OtherPages, null, waiting.Seconds));
            else continue;
            _waiting.Remove(page);
        }
        return found;
    }
}
