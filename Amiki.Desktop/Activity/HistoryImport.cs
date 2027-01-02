using Amiki.Contracts.Desktop;

namespace Amiki.Desktop.Activity;

/// <summary>
/// Works out roughly where time went before Amy was counting, from Chrome's history: each page
/// until the next one, but never more than a while, since an open page isn't always looked at.
/// </summary>
public sealed class HistoryImport(IBrowserHistory history, WebPages pages, ActivityLog log, ActivityChoicesFile choices, TimeProvider clock)
{
    public static readonly TimeSpan Longest = TimeSpan.FromMinutes(10);

    /// <summary>Adds the days before today. Only ever does it once.</summary>
    public void Run()
    {
        if (choices.Current.Imported) return;
        var now = clock.GetLocalNow();
        var today = DateOnly.FromDateTime(now.DateTime);
        var visits = history.Visits(now.AddDays(-ActivityReport.KeepDays));
        var times = new List<RecordedTime>();
        for (var i = 0; i < visits.Count; i++)
        {
            var visit = visits[i];
            var day = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(visit.At, clock.LocalTimeZone).DateTime);
            if (day >= today) break;
            var spent = i + 1 < visits.Count ? visits[i + 1].At - visit.At : Longest;
            if (visit.Open > TimeSpan.Zero && visit.Open < spent) spent = visit.Open;
            if (spent > Longest) spent = Longest;
            var (subject, title) = pages.Keep(visit.Address, PageTitle.Clean(visit.Title));
            if (spent > TimeSpan.Zero && choices.Current.Records(subject)) times.Add(new(day, subject, title, spent.TotalSeconds));
        }
        log.Add(times, rough: true);
        choices.Change(c => c with { Imported = true });
    }
}
