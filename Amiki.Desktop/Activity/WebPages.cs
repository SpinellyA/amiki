namespace Amiki.Desktop.Activity;

/// <summary>Decides what's kept about a web page.</summary>
public sealed class WebPages(DesktopOptions options)
{
    private readonly string? _amiki = Subject.Site(options.Amiki.AbsoluteUri)?.Key;

    /// <summary>Its site and title. Amiki's own titles aren't kept, and neither is anything that isn't a website.</summary>
    public (Subject Subject, string? Title) Keep(string address, string title) =>
        Subject.Site(address) is not { } site ? (Subject.OtherPages, null)
        : (site, site.Key == _amiki || title.Length == 0 ? null : title);
}
