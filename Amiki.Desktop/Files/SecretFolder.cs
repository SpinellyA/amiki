using System.Diagnostics.CodeAnalysis;
using Amiki.Desktop.Encryption;
using Amiki.Desktop.Settings;
using Amiki.Desktop.Tags;

namespace Amiki.Desktop.Files;

/// <summary>
/// The secret folder. It has to be new or empty when it's chosen, and then gets a hidden marker
/// file. Everything checks the marker first, so a folder without it is never touched.
/// </summary>
public sealed class SecretFolder(FolderRules rules, DesktopSettingsFile settings)
{
    public const string MarkerName = ".amy";

    /// <summary>Where encrypted files go, inside the secret folder.</summary>
    public const string LockedFolderName = "Locked files";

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

    /// <summary>Written in the folder's marker. Survives moving the folder and reinstalling Amy.</summary>
    public Guid Id => settings.Read().FolderId ?? throw new InvalidOperationException("There's no secret folder yet.");

    /// <summary>Your ordinary files in there: not Amy's own, and not the encrypted ones.</summary>
    public static IEnumerable<FileInfo> Files(string folder) =>
        new DirectoryInfo(folder).EnumerateFiles("*", Inside).Where(f => !IsAmys(f, folder));

    private static bool IsAmys(FileInfo file, string folder) =>
        IsIn(file, folder)
            ? file.Name is MarkerName or KeyFiles.Name or TagBookFile.Name or TagBookFile.UnfinishedName
            : IsIn(file, Path.Combine(folder, LockedFolderName)) && file.Name.Contains(LockedFileFormat.Extension);

    private static bool IsIn(FileInfo file, string folder) => file.DirectoryName!.Equals(folder, StringComparison.OrdinalIgnoreCase);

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
