namespace Amiki.Desktop.Activity;

/// <summary>One visit in the browser's history.</summary>
/// <param name="Open">How long the page was open, looked at or not. Zero when the browser doesn't say.</param>
public sealed record PageVisit(string Address, string Title, DateTimeOffset At, TimeSpan Open);
