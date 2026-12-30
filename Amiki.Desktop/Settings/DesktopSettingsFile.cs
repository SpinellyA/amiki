using System.Security.Cryptography;
using System.Text.Json;

namespace Amiki.Desktop.Settings;

/// <summary>The helper's settings, kept in your Windows user folder. The first read makes up the private code.</summary>
public sealed class DesktopSettingsFile(string path)
{
    private readonly Lock _lock = new();
    private DesktopSettings? _settings;

    public static string DefaultPath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "AmikiDesktop", "settings.json");

    /// <summary>Where Amy keeps things of her own.</summary>
    public string Folder => Path.GetDirectoryName(path)!;

    public DesktopSettings Read()
    {
        lock (_lock)
        {
            if (_settings is not null) return _settings;
            if (File.Exists(path)) return _settings = JsonSerializer.Deserialize<DesktopSettings>(File.ReadAllText(path))!;
            return Write(new DesktopSettings(Convert.ToHexString(RandomNumberGenerator.GetBytes(32))));
        }
    }

    public void SetFolder(string folder, Guid id)
    {
        lock (_lock) Write(Read() with { FolderPath = folder, FolderId = id });
    }

    // Written beside the real file and swapped in, so a crash never leaves half a file.
    private DesktopSettings Write(DesktopSettings settings)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path + ".new", JsonSerializer.Serialize(settings));
        File.Move(path + ".new", path, overwrite: true);
        return _settings = settings;
    }
}
