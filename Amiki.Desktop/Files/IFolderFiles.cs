using Amiki.Contracts.Desktop;

namespace Amiki.Desktop.Files;

/// <summary>
/// The files of one place, whether they're ordinary (<see cref="PlainFiles"/>) or encrypted
/// (<see cref="Encryption.EncryptedFiles"/>). Paths are as listed: "Trip/beach.jpg".
/// </summary>
public interface IFolderFiles
{
    /// <summary>What's directly in a folder: folders first, then files, newest first. Null when there's no such folder.</summary>
    IReadOnlyList<FolderEntry>? List(string? path);

    /// <summary>Every file, from all folders.</summary>
    IReadOnlyList<FolderEntry> All();

    bool Has(string path);

    /// <summary>A small JPEG, or null when there isn't one.</summary>
    Task<byte[]?> ThumbnailAsync(string path, CancellationToken ct);

    /// <summary>Opens a file the best way there is. Null when it isn't there.</summary>
    Task<OpenedFile?> OpenAsync(string path, bool inWindows, CancellationToken ct);

    /// <summary>A file you can look at, picked at random, or null when there isn't one.</summary>
    string? PickRandom();

    /// <summary>Moves a file in and returns the path it got.</summary>
    Task<string> AddAsync(FileInfo file);

    /// <summary>Moves a file out, to an ordinary one.</summary>
    Task TakeOutAsync(string path, string destination);
}
