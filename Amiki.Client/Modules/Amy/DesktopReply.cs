namespace Amiki.Modules.Amy;

/// <summary>What came back from the helper: the answer, or a problem in words to show.</summary>
public sealed record DesktopReply<T>(T? Value, string? Problem = null, DesktopLink Link = DesktopLink.Connected);
