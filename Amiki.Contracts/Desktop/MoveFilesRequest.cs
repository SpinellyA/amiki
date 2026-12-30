namespace Amiki.Contracts.Desktop;

/// <summary>Move these files from Downloads into the secret folder. Names only: never a path.</summary>
public sealed record MoveFilesRequest(IReadOnlyList<string> Names);
