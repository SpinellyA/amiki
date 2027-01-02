namespace Amiki.Contracts.Desktop;

/// <summary>"Pages of this site with these words in the title are productive." Goes before what the site itself is.</summary>
/// <param name="Key">The site's <see cref="ActivityItem.Key"/>.</param>
/// <param name="Kind">Saving a rule as <see cref="ActivityKind.Unsorted"/> removes it.</param>
public sealed record PageRule(string Key, string Words, ActivityKind Kind);
