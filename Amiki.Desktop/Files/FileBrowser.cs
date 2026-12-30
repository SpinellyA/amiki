using System.Diagnostics.CodeAnalysis;
using Amiki.Contracts.Desktop;

namespace Amiki.Desktop.Files;

/// <summary>
/// Looks around in the secret folder and Downloads. Every path that comes in from Amiki goes
/// through <see cref="Find"/>, which only ever answers with something inside that place.
/// </summary>
public sealed class FileBrowser(SecretFolder secret, DesktopOptions options)
{
    private static readonly string[] Unfinished = [".crdownload", ".part", ".partial", ".tmp", ".download"];

    private const FileAttributes Skipped = FileAttributes.Hidden | FileAttributes.System | FileAttributes.ReparsePoint;

    private static readonly EnumerationOptions Listed = new() { IgnoreInaccessible = true, AttributesToSkip = Skipped };

    /// <summary>The top folder of a place, or why it can't be used right now.</summary>
    public bool TryGetTop(FilePlace place, [NotNullWhen(true)] out string? top, [NotNullWhen(false)] out string? problem)
    {
        if (place == FilePlace.Secret) return secret.TryGet(out top, out problem);
        top = options.Downloads;
        problem = Directory.Exists(top) ? null : "The Downloads folder isn't there.";
        return problem is null;
    }

    /// <summary>What's directly in a folder: folders first, then files, newest first. Null when there's no such folder.</summary>
    public static IReadOnlyList<FolderEntry>? List(string top, string? path)
    {
        var folder = string.IsNullOrEmpty(path) ? new DirectoryInfo(top) : Find(top, path) as DirectoryInfo;
        return folder?.EnumerateFileSystemInfos("*", Listed)
            .Where(i => i is DirectoryInfo || !Unfinished.Contains(i.Extension.ToLowerInvariant()))
            .Select(i => new FolderEntry(i.Name, Path.GetRelativePath(top, i.FullName).Replace('\\', '/'), i is DirectoryInfo, (i as FileInfo)?.Length ?? 0, i.LastWriteTime))
            .OrderByDescending(e => e.IsFolder).ThenByDescending(e => e.ChangedAt)
            .ToList();
    }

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
