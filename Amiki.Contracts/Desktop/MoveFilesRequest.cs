namespace Amiki.Contracts.Desktop;

/// <summary>Move these files from Downloads into the secret folder.</summary>
/// <param name="Paths">From the top of Downloads, as listed. Anything leading outside is refused.</param>
public sealed record MoveFilesRequest(IReadOnlyList<string> Paths);
