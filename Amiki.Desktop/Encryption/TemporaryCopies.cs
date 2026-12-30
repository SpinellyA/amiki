using Amiki.Desktop.Settings;

namespace Amiki.Desktop.Encryption;

/// <summary>
/// Readable copies for programs that can't read from Amy, like Word. They're read-only, because
/// changes wouldn't reach the encrypted file, and they're deleted when the folder locks.
/// </summary>
public sealed class TemporaryCopies(DesktopSettingsFile settings)
{
    private readonly string _folder = Path.Combine(settings.Folder, "open");

    public async Task<string> MakeAsync(string name, Stream contents, CancellationToken ct)
    {
        var folder = Path.Combine(_folder, Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(folder);
        var path = Path.Combine(folder, name);
        await using (var copy = new FileStream(path, FileMode.CreateNew)) await contents.CopyToAsync(copy, ct);
        File.SetAttributes(path, FileAttributes.ReadOnly);
        return path;
    }

    /// <summary>Deletes them all. One that's still open in a program stays until the next try.</summary>
    public void Clear()
    {
        if (!Directory.Exists(_folder)) return;
        foreach (var folder in new DirectoryInfo(_folder).EnumerateDirectories())
        {
            try
            {
                foreach (var file in folder.EnumerateFiles()) file.IsReadOnly = false;
                folder.Delete(recursive: true);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { /* still open; AutoLock tries again */ }
        }
    }
}
