using Amiki.Contracts.Desktop;

namespace Amiki.Desktop.Files;

/// <summary>The files directly in the Downloads folder, newest first.</summary>
public sealed class Downloads(string folder)
{
    private static readonly string[] Unfinished = [".crdownload", ".part", ".partial", ".tmp", ".download"];

    private static readonly EnumerationOptions TopOnly = new()
    {
        IgnoreInaccessible = true,
        AttributesToSkip = FileAttributes.Hidden | FileAttributes.System | FileAttributes.ReparsePoint,
    };

    public IReadOnlyList<DownloadedFile> List() =>
        [.. Files().OrderByDescending(f => f.LastWriteTime).Select(f => new DownloadedFile(f.Name, f.Length, f.LastWriteTime))];

    /// <summary>The file with exactly that name, or null. A path never matches a name in the list.</summary>
    public FileInfo? Find(string name) => Files().FirstOrDefault(f => f.Name.Equals(name, StringComparison.OrdinalIgnoreCase));

    private IEnumerable<FileInfo> Files() => !Directory.Exists(folder)
        ? []
        : new DirectoryInfo(folder).EnumerateFiles("*", TopOnly).Where(f => !Unfinished.Contains(f.Extension.ToLowerInvariant()));
}
