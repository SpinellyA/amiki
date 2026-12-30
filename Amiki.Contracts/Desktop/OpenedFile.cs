namespace Amiki.Contracts.Desktop;

/// <param name="Path">Where it is in its place, as listed.</param>
/// <param name="View">When it's shown in Amiki: the address to get it from, below Amy's own.</param>
/// <param name="ContentType">When it's shown in Amiki: what it is, like "image/png".</param>
public sealed record OpenedFile(string Name, OpenedAs As, string? Path = null, string? View = null, string? ContentType = null);
