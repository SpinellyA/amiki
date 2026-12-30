using System.Diagnostics.CodeAnalysis;
using Amiki.Contracts.Desktop;
using Amiki.Desktop.Settings;

namespace Amiki.Desktop.Files;

/// <summary>
/// The secret folder. It has to be new or empty when it's chosen, and then gets a hidden marker
/// file. Everything checks the marker first, so a folder without it is never touched.
/// </summary>
public sealed class SecretFolder(FolderRules rules, DesktopSettingsFile settings)
{
    public const string MarkerName = ".amy";

    /// <summary>Files Windows opens in a viewer. Never programs or scripts: a random pick mustn't run anything.</summary>
    private static readonly HashSet<string> Viewable = new(StringComparer.OrdinalIgnoreCase)
    {
        ".jpg", ".jpeg", ".png", ".gif", ".webp", ".bmp", ".heic", ".avif", ".tif", ".tiff",
        ".mp4", ".mkv", ".mov", ".avi", ".webm", ".wmv", ".m4v",
        ".mp3", ".m4a", ".wav", ".flac", ".ogg",
        ".pdf", ".txt", ".md", ".epub", ".docx", ".pptx", ".xlsx",
    };

    // Links are skipped, so nothing outside the folder is ever reached through it.
    private static readonly EnumerationOptions Inside = new()
    {
        RecurseSubdirectories = true,
        IgnoreInaccessible = true,
        AttributesToSkip = FileAttributes.ReparsePoint | FileAttributes.System,
    };

    /// <summary>Chooses the folder, creating it if needed. Returns why not, or null when it's set.</summary>
    public string? Choose(string? path)
    {
        if (rules.Problem(path) is { } problem) return problem;
        var folder = FolderRules.Clean(path!);
        if (File.Exists(folder)) return "That's a file, not a folder.";
        if (!Directory.Exists(Path.GetDirectoryName(folder))) return "The folder it would go in doesn't exist.";
        try
        {
            Directory.CreateDirectory(folder);
            if (ReadMarker(folder) is not { } id)
            {
                if (Directory.EnumerateFileSystemEntries(folder).Any())
                    return "That folder already has things in it. Pick a new or empty one, then move your files in.";
                id = Mark(folder);
            }
            settings.SetFolder(folder, id);
            return null;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return "Windows wouldn't let the helper use that folder.";
        }
    }

    /// <summary>The folder, checked again right now, or why it can't be used.</summary>
    public bool TryGet([NotNullWhen(true)] out string? folder, [NotNullWhen(false)] out string? problem)
    {
        var saved = settings.Read();
        folder = saved.FolderPath;
        problem = folder is null ? "Choose a secret folder first."
            : !Directory.Exists(folder) ? "The secret folder isn't there. Was it moved, or is its drive unplugged?"
            : rules.Problem(folder)
              ?? (ReadMarker(folder) != saved.FolderId ? "That folder has lost its marker, so it's being left alone." : null);
        return problem is null;
    }

    public SecretFolderStatus Status()
    {
        if (!TryGet(out var folder, out var problem)) return new(folder, folder is null ? null : problem, 0, 0);
        var files = Files(folder).ToList();
        return new(folder, null, files.Count, files.Sum(f => f.Length));
    }

    /// <summary>A file you can look at, picked at random, or null when there isn't one.</summary>
    public static FileInfo? PickRandom(string folder)
    {
        var files = Files(folder).Where(f => Viewable.Contains(f.Extension)).ToList();
        return files.Count == 0 ? null : files[Random.Shared.Next(files.Count)];
    }

    private static IEnumerable<FileInfo> Files(string folder) =>
        new DirectoryInfo(folder).EnumerateFiles("*", Inside).Where(f => f.Name != MarkerName);

    private static Guid Mark(string folder)
    {
        var id = Guid.NewGuid();
        var marker = Path.Combine(folder, MarkerName);
        File.WriteAllText(marker, id.ToString());
        File.SetAttributes(marker, FileAttributes.Hidden);
        return id;
    }

    private static Guid? ReadMarker(string folder)
    {
        var marker = Path.Combine(folder, MarkerName);
        return File.Exists(marker) && Guid.TryParse(File.ReadAllText(marker), out var id) ? id : null;
    }
}
