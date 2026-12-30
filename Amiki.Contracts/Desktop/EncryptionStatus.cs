namespace Amiki.Contracts.Desktop;

/// <param name="Waiting">Ordinary files in the folder that aren't encrypted yet.</param>
/// <param name="Damaged">Encrypted files that can't be read with this key.</param>
public sealed record EncryptionStatus(EncryptionState State, int Waiting = 0, long WaitingBytes = 0, int Damaged = 0);
