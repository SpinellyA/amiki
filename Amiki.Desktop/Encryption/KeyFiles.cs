using System.Text.Json;
using Amiki.Desktop.Settings;

namespace Amiki.Desktop.Encryption;

/// <summary>
/// Keeps the key file in two places: hidden in the secret folder, so the folder can move to another
/// PC, and next to Amy's settings, in case the first is deleted.
/// </summary>
public sealed class KeyFiles(DesktopSettingsFile settings)
{
    public const string Name = ".amy-key";

    public static bool IsIn(string folder) => File.Exists(Path.Combine(folder, Name));

    public KeyFile? Read(string folder, Guid folderId) => Read(Path.Combine(folder, Name)) ?? Read(Spare(folderId));

    public void Write(string folder, Guid folderId, KeyFile key)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Spare(folderId))!);
        Write(Spare(folderId), key);
        Write(Path.Combine(folder, Name), key);
        File.SetAttributes(Path.Combine(folder, Name), FileAttributes.Hidden);
    }

    /// <summary>Only the folder's own: the spare stays, for encrypted files you may have backed up elsewhere.</summary>
    public static void RemoveFrom(string folder) => File.Delete(Path.Combine(folder, Name));

    private string Spare(Guid folderId) => Path.Combine(settings.Folder, "keys", $"{folderId:N}.json");

    private static KeyFile? Read(string path)
    {
        if (!File.Exists(path)) return null;
        try { return JsonSerializer.Deserialize<KeyFile>(File.ReadAllBytes(path)); }
        catch (JsonException) { return null; }
    }

    // Written beside the real file and swapped in, so a crash never leaves half a key.
    private static void Write(string path, KeyFile key)
    {
        using (var file = File.Create(path + ".new"))
        {
            JsonSerializer.Serialize(file, key);
            file.Flush(flushToDisk: true);
        }
        File.Move(path + ".new", path, overwrite: true);
    }
}
