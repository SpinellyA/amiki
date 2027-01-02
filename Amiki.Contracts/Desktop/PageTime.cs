namespace Amiki.Contracts.Desktop;

/// <summary>Time on one page of a site, by the page's title.</summary>
public sealed record PageTime(string Title, int Seconds, ActivityKind Kind);
