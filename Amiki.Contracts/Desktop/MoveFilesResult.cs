namespace Amiki.Contracts.Desktop;

/// <param name="Problems">One line per file that stayed where it was, and why.</param>
public sealed record MoveFilesResult(int Moved, IReadOnlyList<string> Problems);
