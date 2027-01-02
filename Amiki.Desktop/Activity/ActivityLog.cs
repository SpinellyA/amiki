using System.Globalization;
using System.Text.Json;
using Amiki.Contracts.Desktop;
using Amiki.Desktop.Settings;

namespace Amiki.Desktop.Activity;

/// <summary>What was recorded, one file per day next to Amy's settings. It never leaves this PC.</summary>
public sealed class ActivityLog(DesktopSettingsFile settings)
{
    private const string DayFormat = "yyyy-MM-dd";

    private readonly Lock _lock = new();

    private string Folder => Path.Combine(settings.Folder, "activity");

    public void Add(IEnumerable<RecordedTime> times, bool rough = false)
    {
        lock (_lock)
            foreach (var day in times.GroupBy(t => t.Day))
            {
                var recorded = ReadFile(day.Key) ?? RecordedDay.Empty(rough);
                foreach (var time in day) recorded.Add(time);
                Write(day.Key, recorded);
            }
    }

    public RecordedDay Read(DateOnly day)
    {
        lock (_lock) return ReadFile(day) ?? RecordedDay.Empty();
    }

    /// <summary>Deletes everything about one app or site.</summary>
    public void Forget(string key)
    {
        lock (_lock)
            foreach (var day in Days())
                if (ReadFile(day) is { } recorded && recorded.Items.Remove(key)) Write(day, recorded);
    }

    public void DeleteAll() => Delete(_ => true);

    public void DeleteOld(DateOnly today) => Delete(day => day < today.AddDays(-ActivityReport.KeepDays));

    private void Delete(Func<DateOnly, bool> which)
    {
        lock (_lock)
            foreach (var day in Days().Where(which)) File.Delete(PathOf(day));
    }

    private List<DateOnly> Days()
    {
        var days = new List<DateOnly>();
        if (!Directory.Exists(Folder)) return days;
        foreach (var file in Directory.EnumerateFiles(Folder, "*.json"))
            if (DateOnly.TryParseExact(Path.GetFileNameWithoutExtension(file), DayFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out var day))
                days.Add(day);
        return days;
    }

    private RecordedDay? ReadFile(DateOnly day)
    {
        if (!File.Exists(PathOf(day))) return null;
        try { return JsonSerializer.Deserialize<RecordedDay>(File.ReadAllText(PathOf(day))); }
        catch (JsonException) { return null; } // damaged, by a power cut for example: that day starts over
    }

    // Written beside the real file and swapped in, so a crash never leaves half a file.
    private void Write(DateOnly day, RecordedDay recorded)
    {
        Directory.CreateDirectory(Folder);
        var path = PathOf(day);
        File.WriteAllText(path + ".new", JsonSerializer.Serialize(recorded));
        File.Move(path + ".new", path, overwrite: true);
    }

    private string PathOf(DateOnly day) => Path.Combine(Folder, day.ToString(DayFormat, CultureInfo.InvariantCulture) + ".json");
}
