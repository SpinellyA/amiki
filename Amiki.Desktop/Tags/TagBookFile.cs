using System.Text.Json;
using Amiki.Desktop.Encryption;

namespace Amiki.Desktop.Tags;

/// <summary>
/// Where the tags are kept: a hidden file in the secret folder, so they move along with it. It names
/// files, so it's encrypted with the same key whenever the folder is.
/// </summary>
public static class TagBookFile
{
    public const string Name = ".amy-tags";

    /// <summary>What it's called while it's being written, before it's swapped in.</summary>
    public const string UnfinishedName = Name + ".new";

    /// <param name="open">The unlocked folder, or null when it isn't encrypted.</param>
    /// <exception cref="InvalidDataException">It's damaged. It's left as it is, never started over.</exception>
    public static TagBook Read(string folder, OpenVault? open)
    {
        var path = Path.Combine(folder, Name);
        if (!File.Exists(path)) return new TagBook();
        try
        {
            var json = !IsSealed(path) ? File.ReadAllBytes(path)
                : open?.ReadNote(path) ?? throw new InvalidDataException("The tags are encrypted, but the folder isn't.");
            return new TagBook(JsonSerializer.Deserialize<TagBookContents>(json) ?? throw new InvalidDataException("The tags file is empty."));
        }
        catch (Exception ex) when (ex is JsonException or ArgumentNullException) { throw new InvalidDataException("The tags file is damaged.", ex); }
    }

    public static async Task WriteAsync(string folder, OpenVault? open, TagBook book)
    {
        var (path, unfinished) = (Path.Combine(folder, Name), Path.Combine(folder, UnfinishedName));
        var json = JsonSerializer.SerializeToUtf8Bytes(book.Contents);
        await using (var file = File.Create(unfinished))
        {
            if (open is null) await file.WriteAsync(json);
            else await open.WriteNoteAsync(json, Name, file);
            file.Flush(flushToDisk: true);
        }
        File.Move(unfinished, path, overwrite: true);
        File.SetAttributes(path, FileAttributes.Hidden);
    }

    /// <summary>Encrypts tags that were made before encryption was turned on.</summary>
    public static async Task SealAsync(OpenVault open)
    {
        var path = Path.Combine(open.Folder, Name);
        if (File.Exists(path) && !IsSealed(path)) await WriteAsync(open.Folder, open, Read(open.Folder, null));
    }

    /// <summary>Makes them readable without the key, for when encryption is turned off.</summary>
    public static async Task UnsealAsync(OpenVault open)
    {
        var path = Path.Combine(open.Folder, Name);
        if (File.Exists(path) && IsSealed(path)) await WriteAsync(open.Folder, null, Read(open.Folder, open));
    }

    private static bool IsSealed(string path)
    {
        using var file = File.OpenRead(path);
        Span<byte> start = stackalloc byte[LockedFileFormat.Magic.Length];
        return file.ReadAtLeast(start, start.Length, throwOnEndOfStream: false) == start.Length && start.SequenceEqual(LockedFileFormat.Magic);
    }
}
