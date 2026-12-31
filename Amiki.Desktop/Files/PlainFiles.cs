using Amiki.Contracts.Desktop;
using Amiki.Desktop.Thumbnails;

namespace Amiki.Desktop.Files;

/// <summary>Ordinary files in an ordinary folder: Downloads, or the secret folder before it's encrypted.</summary>
public sealed class PlainFiles(string top, IThumbnailMaker thumbnails, IFileOpener opener) : IFolderFiles
{
    public IReadOnlyList<FolderEntry>? List(string? path) => FileBrowser.List(top, path);

    public IReadOnlyList<FolderEntry> All() => FileBrowser.ListAll(top);

    public bool Has(string path) => FileBrowser.Find(top, path) is FileInfo;

    public async Task<byte[]?> ThumbnailAsync(string path, CancellationToken ct) =>
        FileBrowser.Find(top, path) is FileInfo file && FolderEntry.KindOf(file.Name) != FileKind.Other ? await thumbnails.MakeAsync(file.FullName, ct) : null;

    // Programs, scripts and the like are only shown in their folder: Amy never runs anything.
    public Task<OpenedFile?> OpenAsync(string path, bool inWindows, CancellationToken ct)
    {
        if (FileBrowser.Find(top, path) is not FileInfo file) return Task.FromResult<OpenedFile?>(null);
        var runnable = FolderEntry.KindOf(file.Name) == FileKind.Other;
        if (runnable) opener.Show(file.FullName);
        else opener.Open(file.FullName);
        return Task.FromResult<OpenedFile?>(new(file.Name, runnable ? OpenedAs.ShownInFolder : OpenedAs.InWindows, path));
    }

    public string? PickRandom()
    {
        var files = SecretFolder.Files(top).Where(f => FolderEntry.KindOf(f.Name) != FileKind.Other && !f.Attributes.HasFlag(FileAttributes.Hidden)).ToList();
        return files.Count == 0 ? null : Path.GetRelativePath(top, files[Random.Shared.Next(files.Count)].FullName).Replace('\\', '/');
    }

    public Task<string> AddAsync(FileInfo file)
    {
        var to = FreeName.For(Path.Combine(top, file.Name), Path.Exists);
        File.Move(file.FullName, to, overwrite: false);
        return Task.FromResult(Path.GetFileName(to));
    }

    public Task TakeOutAsync(string path, string destination)
    {
        var file = FileBrowser.Find(top, path) as FileInfo ?? throw new FileNotFoundException("That file isn't there any more.");
        File.Move(file.FullName, FreeName.For(destination, Path.Exists), overwrite: false);
        return Task.CompletedTask;
    }
}
