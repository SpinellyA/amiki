using System.Diagnostics;
using Amiki.Desktop.Files;
using Amiki.Desktop.Settings;

namespace Amiki.Desktop;

/// <summary>
/// Amy: Amiki's helper on your PC. Starting her opens Amiki, already connected; "--background" (used when
/// Windows starts it at sign-in) only runs her quietly. Starting her twice just opens Amiki again.
/// </summary>
internal static class DesktopApp
{
    private static async Task Main(string[] args)
    {
        var config = new ConfigurationBuilder()
            .SetBasePath(AppContext.BaseDirectory)
            .AddJsonFile("desktop.json")
            .AddEnvironmentVariables("AMIKI_DESKTOP_")
            .Build();
        var amiki = new Uri(config["Amiki"] ?? throw new InvalidOperationException("Set \"Amiki\" in desktop.json to your Amiki's address."));
        var settings = new DesktopSettingsFile(config["Settings"] ?? DesktopSettingsFile.DefaultPath);

        using var onlyOne = new Mutex(initiallyOwned: true, @"Local\AmikiDesktop", out var isFirst);
        if (!args.Contains("--background")) OpenAmiki(amiki, settings.Read().Code);
        if (isFirst) await DesktopHost.Build(new DesktopOptions(amiki, config["Downloads"] ?? KnownFolders.Downloads, Source: config["Source"]), settings).RunAsync();
    }

    // The code goes after the #, a part of the address browsers never send to the server.
    private static void OpenAmiki(Uri amiki, string code) =>
        Process.Start(new ProcessStartInfo(new Uri(amiki, $"amy#code={code}").ToString()) { UseShellExecute = true })?.Dispose();
}
