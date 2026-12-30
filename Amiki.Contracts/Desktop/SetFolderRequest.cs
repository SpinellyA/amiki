namespace Amiki.Contracts.Desktop;

/// <summary>Use this folder as the secret folder. It's created if it doesn't exist.</summary>
public sealed record SetFolderRequest(string Path);
