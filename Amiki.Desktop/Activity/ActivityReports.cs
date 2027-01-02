using Amiki.Contracts.Desktop;
using Amiki.Domain.Activity;

namespace Amiki.Desktop.Activity;

/// <summary>Adds up recorded days. Kinds are applied here, so sorting something also changes past days.</summary>
public sealed class ActivityReports(ActivityLog log, ActivityChoicesFile file)
{
    private const int MostPages = 50;

    public ActivityReport Between(DateOnly from, DateOnly to)
    {
        var choices = file.Current;
        var days = new List<ActivityDay>();
        var items = new Dictionary<string, RecordedItem>();
        for (var day = from; day <= to; day = day.AddDays(1))
        {
            var recorded = log.Read(day);
            var time = new ActivityTime();
            foreach (var (key, item) in recorded.Items)
            {
                time += Split(choices, key, item);
                if (!items.TryGetValue(key, out var sum)) items[key] = sum = new(item.Name, []);
                foreach (var (page, seconds) in item.Pages) sum.Pages[page] = sum.Pages.GetValueOrDefault(page) + seconds;
            }
            days.Add(new(day, time, recorded.Rough));
        }
        return new(choices.On, days, [.. items.Select(i => Item(choices, i.Key, i.Value)).OrderByDescending(i => i.Time.Total)], choices.Rules, choices.Never);
    }

    /// <summary>What Amiki's chat may know: names and minutes of the last month. No page titles.</summary>
    public IReadOnlyList<SharedDay> Summary(DateOnly today)
    {
        var choices = file.Current;
        var days = new List<SharedDay>();
        for (var day = today; day > today.AddDays(-SharedActivity.MaxDays); day = day.AddDays(-1))
        {
            var recorded = log.Read(day);
            var items = recorded.Items.Select(i => (i.Value.Name, Time: Split(choices, i.Key, i.Value))).OrderByDescending(i => i.Time.Total).ToList();
            var shared = items.Take(SharedActivity.MaxItems).Select(i => Share(i.Name, i.Time)).ToList();
            if (items.Count > SharedActivity.MaxItems)
                shared.Add(Share("Everything else", items.Skip(SharedActivity.MaxItems).Aggregate(new ActivityTime(), (sum, i) => sum + i.Time)));
            shared.RemoveAll(i => i.Total == 0);
            if (shared.Count > 0) days.Add(new(day, recorded.Rough, shared));
        }
        return days;
    }

    private static SharedItem Share(string name, ActivityTime time)
    {
        return new(name.Length > SharedActivity.MaxName ? name[..SharedActivity.MaxName] : name,
            Minutes(time.Productive), Minutes(time.Neutral), Minutes(time.Brainrot), Minutes(time.Unsorted));

        static int Minutes(int seconds) => (int)Math.Round(seconds / 60.0);
    }

    private static ActivityItem Item(ActivityChoices choices, string key, RecordedItem item) =>
        new(key, item.Name, choices.KindOf(key), Split(choices, key, item),
            [.. item.Pages.Where(p => p.Key.Length > 0)
                .OrderByDescending(p => p.Value)
                .Take(MostPages)
                .Select(p => new PageTime(p.Key, Whole(p.Value), choices.KindOf(key, p.Key)))]);

    private static ActivityTime Split(ActivityChoices choices, string key, RecordedItem item) =>
        item.Pages.GroupBy(p => choices.KindOf(key, p.Key))
            .Aggregate(new ActivityTime(), (time, pages) => time.Plus(pages.Key, Whole(pages.Sum(p => p.Value))));

    private static int Whole(double seconds) => (int)Math.Round(seconds);
}
