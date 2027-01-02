using System.Text.Json;
using Amiki.Desktop.Settings;

namespace Amiki.Desktop.Activity;

/// <summary>Keeps <see cref="ActivityChoices"/> next to Amy's settings.</summary>
public sealed class ActivityChoicesFile(DesktopSettingsFile settings)
{
    private readonly Lock _lock = new();
    private ActivityChoices? _choices;

    private string FilePath => Path.Combine(settings.Folder, "activity.json");

    public ActivityChoices Current
    {
        get
        {
            lock (_lock)
                return _choices ??= File.Exists(FilePath)
                    ? JsonSerializer.Deserialize<ActivityChoices>(File.ReadAllText(FilePath))!
                    : ActivityChoices.None;
        }
    }

    public void Change(Func<ActivityChoices, ActivityChoices> change)
    {
        lock (_lock)
        {
            var changed = change(Current);
            Directory.CreateDirectory(settings.Folder);
            File.WriteAllText(FilePath + ".new", JsonSerializer.Serialize(changed));
            File.Move(FilePath + ".new", FilePath, overwrite: true);
            _choices = changed;
        }
    }
}
