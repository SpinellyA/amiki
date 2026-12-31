using System.Security.Cryptography;
using Amiki.Contracts.Desktop;
using Amiki.Desktop.Files;
using Amiki.Desktop.Thumbnails;

namespace Amiki.Desktop.Encryption;

/// <summary>
/// The secret folder while it's unlocked: what's in it, and putting files in and taking them out.
/// Encrypted files have random names; the real ones are only known here, in memory.
/// The rule for both directions: the old copy is removed only after the new one has been read back
/// from start to end and matches.
/// </summary>
public sealed class OpenVault
{
    private const string Unfinished = ".partial";
    private static readonly TimeSpan ThumbnailPatience = TimeSpan.FromSeconds(10);

    private readonly VaultKey _key;
    private readonly IThumbnailMaker _thumbnails;
    private readonly SemaphoreSlim _writing = new(1);
    private readonly Lock _lock = new();
    private readonly Dictionary<string, StoredFile> _files = new(StringComparer.OrdinalIgnoreCase);
    private bool _closed;

    /// <summary>Reads the real name of every encrypted file in the folder.</summary>
    public OpenVault(string folder, VaultKey key, IThumbnailMaker thumbnails)
    {
        (Folder, _key, _thumbnails) = (folder, key, thumbnails);
        foreach (var file in LockedFiles(folder))
        {
            try
            {
                using var stream = new LockedFileStream(file, key);
                var path = FreeName.For(stream.Info.Path, _files.ContainsKey);
                _files[path] = new(file, stream.Info with { Path = path });
            }
            catch (Exception ex) when (ex is IOException or InvalidDataException or UnauthorizedAccessException) { Damaged++; }
        }
    }

    public string Folder { get; }

    /// <summary>Encrypted files that couldn't be read. They're left alone.</summary>
    public int Damaged { get; }

    public IReadOnlyList<LockedFileInfo> Files
    {
        get { lock (_lock) return [.. _files.Values.Select(f => f.Info)]; }
    }

    public static string LockedFolder(string folder) => Path.Combine(folder, SecretFolder.LockedFolderName);

    public static IEnumerable<string> LockedFiles(string folder) =>
        Directory.Exists(LockedFolder(folder)) ? Directory.EnumerateFiles(LockedFolder(folder), "*" + LockedFileFormat.Extension) : [];

    public LockedFileInfo? Find(string path) => Stored(path)?.Info;

    /// <summary>The file's real contents, decrypted as they're read. Null when it isn't there.</summary>
    public LockedFileStream? Read(string path, Action? used = null) => Stored(path) is { } file ? new(file.Location, _key, used) : null;

    /// <summary>
    /// Encrypts a file into the folder and removes the original. Returns the path it got: "a (2).jpg"
    /// when another file already has that name.
    /// </summary>
    /// <param name="path">What to call it in here, like "Trip/beach.jpg".</param>
    /// <param name="resume">
    /// When the very same file is already in here, only remove the original: an earlier run was cut
    /// off right before that last step.
    /// </param>
    public async Task<string> AddAsync(FileInfo original, string path, bool resume = false, Action<long>? progress = null, CancellationToken ct = default)
    {
        await _writing.WaitAsync(ct);
        try
        {
            ObjectDisposedException.ThrowIf(_closed, this);
            // Held open from the first read until it's removed, so no program can change it in between.
            await using var plain = new FileStream(original.FullName, FileMode.Open, FileAccess.Read, FileShare.Read | FileShare.Delete, 1, FileOptions.SequentialScan);
            if (resume && Stored(path) is { } twin && await IsSameAsync(plain, twin, ct))
            {
                Remove(original);
                progress?.Invoke(plain.Length);
                return path;
            }

            var info = new LockedFileInfo(FreePath(path), plain.Length, File.GetLastWriteTimeUtc(original.FullName));
            NeedRoom(Folder, plain.Length);
            Directory.CreateDirectory(LockedFolder(Folder));
            var location = Path.Combine(LockedFolder(Folder), Guid.NewGuid().ToString("N") + LockedFileFormat.Extension);
            var thumbnail = await ThumbnailAsync(original.FullName, ct);
            try
            {
                byte[] hash;
                await using (var locked = Create(location + Unfinished))
                {
                    hash = await LockedFileWriter.WriteAsync(plain, locked, info, thumbnail, _key, progress, ct);
                    locked.Flush(flushToDisk: true);
                }
                await using (var written = new LockedFileStream(location + Unfinished, _key))
                {
                    written.CheckEmpty();
                    if (written.Info != info || !await MatchesAsync(written, hash, ct)) throw new InvalidDataException("The encrypted copy didn't match.");
                }
                File.Move(location + Unfinished, location);
            }
            catch
            {
                File.Delete(location + Unfinished);
                throw;
            }

            try { Remove(original); }
            catch
            {
                if (File.Exists(original.FullName)) File.Delete(location); // still there, so it stays the only copy
                throw;
            }
            lock (_lock) _files[info.Path] = new(location, info);
            return info.Path;
        }
        finally { _writing.Release(); }
    }

    /// <summary>Decrypts a file back to an ordinary one and removes the encrypted copy.</summary>
    /// <returns>Where it ended up: "a (2).jpg" when something was already there.</returns>
    public async Task<string> TakeOutAsync(string path, string destination, Action<long>? progress = null, CancellationToken ct = default)
    {
        await _writing.WaitAsync(ct);
        try
        {
            ObjectDisposedException.ThrowIf(_closed, this);
            var file = Stored(path) ?? throw new FileNotFoundException("That file isn't in the secret folder any more.");
            var folder = Path.GetDirectoryName(destination)!;
            Directory.CreateDirectory(folder);
            NeedRoom(folder, file.Info.Bytes);
            destination = FreeName.For(destination, Path.Exists);
            var unfinished = FreeName.For(destination + Unfinished, Path.Exists);
            try
            {
                byte[] hash;
                await using (var plain = Create(unfinished))
                {
                    await using var locked = new LockedFileStream(file.Location, _key);
                    locked.CheckEmpty();
                    hash = await CopyAsync(locked, plain, progress, ct);
                    plain.Flush(flushToDisk: true);
                }
                await using (var written = File.OpenRead(unfinished))
                    if (!await MatchesAsync(written, hash, ct)) throw new InvalidDataException("The decrypted copy didn't match.");
                File.SetLastWriteTimeUtc(unfinished, file.Info.ChangedAtUtc);
                File.Move(unfinished, destination);
            }
            catch
            {
                File.Delete(unfinished);
                throw;
            }
            lock (_lock) _files.Remove(file.Info.Path);
            File.Delete(file.Location);
            return destination;
        }
        finally { _writing.Release(); }
    }

    /// <summary>Encrypts something of Amy's own, like the tags, in the same way as a file.</summary>
    public Task WriteNoteAsync(byte[] note, string name, Stream to) =>
        LockedFileWriter.WriteAsync(new MemoryStream(note), to, new(name, note.Length, DateTime.UtcNow), null, _key, null, CancellationToken.None);

    /// <exception cref="InvalidDataException">It's damaged, or was encrypted with another key.</exception>
    public byte[] ReadNote(string location)
    {
        using var stream = new LockedFileStream(location, _key);
        var note = new byte[stream.Length];
        stream.ReadExactly(note);
        return note;
    }

    /// <summary>Clears out what a run that was cut off left behind. The originals of those are still there.</summary>
    public async Task RemoveUnfinishedAsync()
    {
        await _writing.WaitAsync();
        try
        {
            if (!Directory.Exists(LockedFolder(Folder))) return;
            foreach (var file in Directory.EnumerateFiles(LockedFolder(Folder), "*" + LockedFileFormat.Extension + Unfinished)) File.Delete(file);
        }
        finally { _writing.Release(); }
    }

    /// <summary>Waits for the file being worked on, then forgets the key and all names.</summary>
    public async Task CloseAsync()
    {
        await _writing.WaitAsync();
        try
        {
            _closed = true;
            _key.Dispose();
            lock (_lock) _files.Clear();
        }
        finally { _writing.Release(); }
    }

    private StoredFile? Stored(string path)
    {
        lock (_lock) return _files.GetValueOrDefault(path);
    }

    private string FreePath(string path)
    {
        lock (_lock) return FreeName.For(path, _files.ContainsKey);
    }

    private async Task<byte[]?> ThumbnailAsync(string path, CancellationToken ct)
    {
        if (FolderEntry.KindOf(path) == FileKind.Other) return null;
        try { return await _thumbnails.MakeAsync(path, ct).WaitAsync(ThumbnailPatience, ct); }
        catch (TimeoutException) { return null; } // Windows is stuck on this one; a missing thumbnail is no reason to stop
    }

    private async Task<bool> IsSameAsync(FileStream plain, StoredFile twin, CancellationToken ct)
    {
        if (plain.Length != twin.Info.Bytes) return false;
        await using var locked = new LockedFileStream(twin.Location, _key);
        locked.CheckEmpty();
        var same = await MatchesAsync(plain, await SHA512.HashDataAsync(locked, ct), ct);
        plain.Position = 0;
        return same;
    }

    private static async Task<bool> MatchesAsync(Stream stream, byte[] hash, CancellationToken ct) =>
        (await SHA512.HashDataAsync(stream, ct)).SequenceEqual(hash);

    private static async Task<byte[]> CopyAsync(Stream from, Stream to, Action<long>? progress, CancellationToken ct)
    {
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA512);
        var piece = new byte[LockedFileFormat.PieceSize];
        while (await from.ReadAsync(piece, ct) is > 0 and var count)
        {
            hash.AppendData(piece, 0, count);
            await to.WriteAsync(piece.AsMemory(0, count), ct);
            progress?.Invoke(count);
        }
        return hash.GetHashAndReset();
    }

    private static FileStream Create(string path) => new(path, FileMode.CreateNew, FileAccess.Write, FileShare.None, 1);

    private static void Remove(FileInfo file)
    {
        file.Refresh();
        if (file.IsReadOnly) file.IsReadOnly = false;
        file.Delete();
    }

    private static void NeedRoom(string folder, long bytes)
    {
        const long spare = 64 * 1024 * 1024;
        if (new DriveInfo(Path.GetPathRoot(folder)!).AvailableFreeSpace < bytes + spare) throw new NoRoomException();
    }
}
