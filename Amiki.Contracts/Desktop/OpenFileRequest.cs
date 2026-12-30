namespace Amiki.Contracts.Desktop;

/// <param name="Path">From the top of its place ("Trip/beach.jpg"), as listed. Anything leading outside is refused.</param>
/// <param name="InWindows">Open it in a Windows program even if Amiki could show it.</param>
public sealed record OpenFileRequest(string Path, bool InWindows = false);
