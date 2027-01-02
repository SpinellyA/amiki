namespace Amiki.Contracts.Desktop;

/// <summary>An app or site you spent time on.</summary>
/// <param name="Key">What Amy knows it by, like "app:code.exe" or "site:youtube.com".</param>
/// <param name="Kind">What it is as a whole. Some of its pages can be something else.</param>
/// <param name="Time">All its time, with those pages counted as what they are.</param>
/// <param name="Pages">The pages with the most time. Empty for apps: their window titles are never saved.</param>
public sealed record ActivityItem(string Key, string Name, ActivityKind Kind, ActivityTime Time, IReadOnlyList<PageTime> Pages);
