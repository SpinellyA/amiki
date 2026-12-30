namespace Amiki.Desktop.Encryption;

/// <summary>Where an encrypted file is on disk, and what it really is.</summary>
internal sealed record StoredFile(string Location, LockedFileInfo Info);
