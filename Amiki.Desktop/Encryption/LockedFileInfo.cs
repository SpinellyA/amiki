namespace Amiki.Desktop.Encryption;

/// <summary>What a file was before it was encrypted. Stored inside it, encrypted too.</summary>
/// <param name="Path">From the top of the secret folder, with forward slashes: "Trip/beach.jpg".</param>
public sealed record LockedFileInfo(string Path, long Bytes, DateTime ChangedAtUtc)
{
    public string Name => Path[(Path.LastIndexOf('/') + 1)..];
}
