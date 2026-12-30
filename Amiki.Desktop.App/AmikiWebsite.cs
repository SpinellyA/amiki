using System.Diagnostics;
using Amiki.Desktop.Settings;

namespace Amiki.Desktop.App;

/// <summary>Opens Amiki in your browser, already connected to Amy.</summary>
public sealed class AmikiWebsite(DesktopOptions options, DesktopSettingsFile settings)
{
    // The code goes after the #, a part of the address browsers never send to the server.
    public void Open() =>
        Process.Start(new ProcessStartInfo(new Uri(options.Amiki, $"amy#code={settings.Read().Code}").ToString()) { UseShellExecute = true })?.Dispose();
}
