using Amiki.Contracts.Desktop;

namespace Amiki.Desktop;

/// <param name="Amiki">The one website the helper listens to.</param>
/// <param name="Downloads">Your Downloads folder, unless desktop.json names another.</param>
/// <param name="Port">Where it listens, on this PC only. Tests use another.</param>
public sealed record DesktopOptions(Uri Amiki, string Downloads, int Port = DesktopAddress.Port)
{
    /// <summary>How a browser names that site when it calls: "https://example.com", with no path.</summary>
    public string Origin => Amiki.GetLeftPart(UriPartial.Authority);
}
