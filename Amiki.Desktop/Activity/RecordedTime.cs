namespace Amiki.Desktop.Activity;

/// <summary>Time to add to the log.</summary>
/// <param name="Page">The page's title, or null when it isn't kept.</param>
public sealed record RecordedTime(DateOnly Day, Subject Subject, string? Page, double Seconds);
