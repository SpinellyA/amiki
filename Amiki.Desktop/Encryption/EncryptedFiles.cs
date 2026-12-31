using System.ComponentModel;
using Amiki.Contracts.Desktop;
using Amiki.Desktop.Files;

namespace Amiki.Desktop.Encryption;

/// <summary>The unlocked secret folder, looked through as if its files were ordinary ones.</summary>
public sealed class EncryptedFiles(OpenVault open, ViewTickets tickets, TemporaryCopies copies, IFileOpener opener) : IFolderFiles
{
    // The page shows text all at once, so a huge log is better off in a program made for it.
    private const long MaxTextSize = 2 * 1024 * 1024;

    public IReadOnlyList<FolderEntry>? List(string? path)
    {
        var top = string.IsNullOrEmpty(path) ? "" : path + "/";
        var inside = open.Files.Where(f => f.Path.StartsWith(top, StringComparison.OrdinalIgnoreCase))
            .Select(f => (File: f, Inner: f.Path[top.Length..])).ToList();
        if (inside.Count == 0) return top.Length == 0 ? [] : null;

        // Folders aren't stored; they exist because files have them in their path.
        var folders = inside.Where(f => f.Inner.Contains('/'))
            .GroupBy(f => f.Inner[..f.Inner.IndexOf('/')], StringComparer.OrdinalIgnoreCase)
            .Select(g => new FolderEntry(g.Key, top + g.Key, true, 0, g.Max(f => f.File.ChangedAtUtc).ToLocalTime()));
        var files = inside.Where(f => !f.Inner.Contains('/'))
            .Select(f => new FolderEntry(f.Inner, f.File.Path, false, f.File.Bytes, f.File.ChangedAtUtc.ToLocalTime()));
        return [.. folders.OrderByDescending(e => e.ChangedAt), .. files.OrderByDescending(e => e.ChangedAt)];
    }

    public IReadOnlyList<FolderEntry> All() => [.. open.Files.Select(f => new FolderEntry(f.Name, f.Path, false, f.Bytes, f.ChangedAtUtc.ToLocalTime()))];

    public bool Has(string path) => open.Find(path) is not null;

    public Task<byte[]?> ThumbnailAsync(string path, CancellationToken ct)
    {
        using var file = open.Read(path);
        return Task.FromResult(file?.Thumbnail());
    }

    public async Task<OpenedFile?> OpenAsync(string path, bool inWindows, CancellationToken ct)
    {
        if (open.Find(path) is not { } file) return null;
        if (FolderEntry.KindOf(file.Name) == FileKind.Other) return new(file.Name, OpenedAs.NotOpened, path);

        var type = BrowserFormats.ContentTypeOf(file.Name);
        if (!inWindows && type is not null && (!type.StartsWith("text/") || file.Bytes <= MaxTextSize))
            return new(file.Name, OpenedAs.InAmiki, path, $"view/{tickets.For(path)}", type);

        await using var contents = open.Read(path)!;
        var copy = await copies.MakeAsync(file.Name, contents, ct);
        opener.Open(copy);
        return new(file.Name, OpenedAs.TemporaryCopy, path);
    }

    public string? PickRandom()
    {
        var files = open.Files.Where(f => FolderEntry.KindOf(f.Name) != FileKind.Other).ToList();
        return files.Count == 0 ? null : files[Random.Shared.Next(files.Count)].Path;
    }

    public Task<string> AddAsync(FileInfo file) => Task.Run(() => open.AddAsync(file, file.Name));

    public Task TakeOutAsync(string path, string destination) => Task.Run(() => open.TakeOutAsync(path, destination));
}
