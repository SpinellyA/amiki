namespace Amiki.Contracts.Desktop;

/// <summary>The recovery key, to be kept somewhere safe. It opens the files without the password.</summary>
public sealed record RecoveryKeyReply(string RecoveryKey);
