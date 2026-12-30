namespace Amiki.Contracts.Desktop;

/// <param name="Files">How many files you were told about. If the folder holds another number by now, nothing starts.</param>
public sealed record StartEncryptionRequest(EncryptionWork Work, int Files);
