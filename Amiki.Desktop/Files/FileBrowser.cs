using Amiki.Contracts.Desktop;

namespace Amiki.Desktop.Files;

/// <summary>
/// Looks around in a folder. Every path that comes in from Amiki goes through <see cref="Find"/>,
/// which only ever answers with something inside that folder.
/// </summary>
public static class FileBrowser
{
    private static readonly string[] Unfinished = [".crdownload", ".part", ".partial", ".tmp", ".download"];

    private const FileAttributes Skipped = FileAttributes.Hidden | FileAttributes.System | FileAttributes.ReparsePoint;

    private static readonly EnumerationOptions Listed = new() { IgnoreInaccessible = true, AttributesToSkip = Skipped };
    private static readonly EnumerationOptions ListedInside = new() { IgnoreInaccessible = true, AttributesToSkip = Skipped, RecurseSubdirectories = true };

    /// <summary>What's directly in a folder: folders first, then files, newest first. Null when there's no such folder.</summary>
    public static IReadOnlyList<FolderEntry>? List(string top, string? path)
    {
        var folder = string.IsNullOrEmpty(path) ? new DirectoryInfo(top) : Find(top, path) as DirectoryInfo;
        return folder?.EnumerateFileSystemInfos("*", Listed)
            .Where(IsFinished).Select(i => Entry(top, i))
            .OrderByDescending(e => e.IsFolder).ThenByDescending(e => e.ChangedAt)
            .ToList();
    }

    /// <summary>Every file in a folder and the folders inside it.</summary>
    public static IReadOnlyList<FolderEntry> ListAll(string top) =>
        [.. new DirectoryInfo(top).EnumerateFiles("*", ListedInside).Where(IsFinished).Select(f => Entry(top, f))];

    private static bool IsFinished(FileSystemInfo item) => item is DirectoryInfo || !Unfinished.Contains(item.Extension.ToLowerInvariant());

    private static FolderEntry Entry(string top, FileSystemInfo item) =>
        new(item.Name, Path.GetRelativePath(top, item.FullName).Replace('\\', '/'), item is DirectoryInfo, (item as FileInfo)?.Length ?? 0, item.LastWriteTime);

    /// <summary>
    /// The file or folder at a listed path, or null. Walks down one name at a time and gives up at
    /// anything that could lead outside: "..", a drive letter, or a link to another folder.
    /// </summary>
    public static FileSystemInfo? Find(string top, string path)
    {
        FileSystemInfo? at = null;
        var folder = top;
        foreach (var name in path.Split('/'))
        {
            if (name.Trim(' ', '.').Length == 0 || name.EndsWith(' ') || name.EndsWith('.') || name.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0) return null;
            var full = Path.Combine(folder, name);
            at = Directory.Exists(full) ? new DirectoryInfo(full) : new FileInfo(full);
            if (!at.Exists || (at.Attributes & Skipped) != 0) return null;
            folder = full;
        }
        return at;
    }
}
