namespace Amiki.Desktop.Activity;

/// <summary>Everything recorded on one day, as it's saved.</summary>
/// <param name="Rough">Worked out from Chrome's history.</param>
/// <param name="Items">By <see cref="Subject.Key"/>.</param>
public sealed record RecordedDay(bool Rough, Dictionary<string, RecordedItem> Items)
{
    public static RecordedDay Empty(bool rough = false) => new(rough, []);

    public void Add(RecordedTime time)
    {
        if (!Items.TryGetValue(time.Subject.Key, out var item)) Items[time.Subject.Key] = item = new(time.Subject.Name, []);
        var page = time.Page ?? "";
        item.Pages[page] = item.Pages.GetValueOrDefault(page) + time.Seconds;
    }
}
