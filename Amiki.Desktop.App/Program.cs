using System.IO;
using System.Windows;
using Amiki.Desktop.Files;
using Amiki.Desktop.Settings;
using Microsoft.Extensions.Configuration;

namespace Amiki.Desktop.App;

/// <summary>
/// Amy: Amiki's helper on your PC. Starting her opens her window; "--background" (used when Windows
/// starts her at sign-in) only shows the tray icon. Starting her twice brings back the first one's window.
/// </summary>
internal static class Program
{
    [STAThread]
    private static void Main(string[] args)
    {
        using var show = new EventWaitHandle(false, EventResetMode.AutoReset, @"Local\AmikiDesktop.Show");
        using var onlyOne = new Mutex(initiallyOwned: true, @"Local\AmikiDesktop", out var isFirst);
        var background = args.Contains("--background");
        if (!isFirst)
        {
            if (!background) show.Set();
            return;
        }

        try
        {
            var config = new ConfigurationBuilder()
                .SetBasePath(AppContext.BaseDirectory)
                .AddJsonFile("desktop.json")
                .AddEnvironmentVariables("AMIKI_DESKTOP_")
                .Build();
            var amiki = new Uri(config["Amiki"] ?? throw new InvalidOperationException("Set \"Amiki\" in desktop.json to your Amiki's address."));
            var settings = new DesktopSettingsFile(config["Settings"] ?? DesktopSettingsFile.DefaultPath);
            var options = new DesktopOptions(amiki, config["Downloads"] ?? KnownFolders.Downloads, Source: config["Source"], ChromeData: config["ChromeData"]);
            new AmyApplication(options, settings, show, startHidden: background).Run();
        }
        catch (Exception ex) when (ex is IOException or InvalidOperationException or UriFormatException)
        {
            MessageBox.Show($"Amy couldn't start.\n\n{ex.Message}", "Amy", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }
}
