namespace Amiki.Contracts.Desktop;

/// <param name="Path">From the top of its place ("Trip/beach.jpg"), as listed. Anything leading outside is refused.</param>
public sealed record OpenFileRequest(string Path);
