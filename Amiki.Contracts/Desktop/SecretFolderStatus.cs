namespace Amiki.Contracts.Desktop;

/// <param name="Path">The secret folder, or null when none is set up.</param>
/// <param name="Problem">Why the folder can't be used right now (moved, unplugged...), or null.</param>
/// <param name="Encryption">Null when there's no usable folder.</param>
public sealed record SecretFolderStatus(string? Path, string? Problem, int Files, long Bytes, EncryptionStatus? Encryption = null);
