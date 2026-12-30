using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Amiki.Data;
using Amiki.Desktop.Settings;
using Amiki.Modules.Amy;
using Microsoft.AspNetCore.Components.WebView.Wpf;
using Microsoft.Extensions.DependencyInjection;
using AppTheme = Amiki.Layout.ThemeMode; // a WPF window has a ThemeMode of its own

namespace Amiki.Desktop.App;

/// <summary>Amy's window. It shows the same pages as Amiki, without needing the internet.</summary>
public sealed class AmyWindow : Window
{
    private readonly BlazorWebView _pages;

    public AmyWindow(DesktopSettingsFile settings, AmikiWebsite website)
    {
        var storage = new FileStorage(Path.Combine(settings.Folder, "window.json"));
        var dark = new DevicePreferences(storage).Get("theme", AppTheme.Dark) == AppTheme.Dark;

        var services = new ServiceCollection();
        services.AddWpfBlazorWebView();
        services.AddAmikiUi();
        services.AddSingleton<IDeviceStorage>(storage);
        services.AddSingleton<IAmyConnection>(new WindowConnection(settings));
        services.AddSingleton(new AmyPanel(typeof(WindowSettings)));
        services.AddSingleton(website);

        Title = "Amy";
        (Width, Height, MinWidth, MinHeight) = (1100, 780, 420, 480);
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString(dark ? "#0E1014" : "#F6F7FB"));
        using (var picture = typeof(AmyWindow).Assembly.GetManifestResourceStream("amy.ico")!)
            Icon = BitmapFrame.Create(picture, BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
        SourceInitialized += (_, _) => DarkTitleBar(dark);

        _pages = new BlazorWebView { HostPage = @"wwwroot\index.html", StartPath = "/amy", Services = services.BuildServiceProvider() };
        _pages.RootComponents.Add(new RootComponent { Selector = "#app", ComponentType = typeof(WindowRoot) });
        // Next to Amy's settings: by default it goes in her program folder, which updates replace.
        _pages.BlazorWebViewInitializing += (_, e) => e.UserDataFolder = Path.Combine(settings.Folder, "window");
        _pages.BlazorWebViewInitialized += (_, e) =>
        {
            e.WebView.DefaultBackgroundColor = dark ? System.Drawing.Color.FromArgb(0x0E, 0x10, 0x14) : System.Drawing.Color.FromArgb(0xF6, 0xF7, 0xFB);
            e.WebView.CoreWebView2.Settings.IsPasswordAutosaveEnabled = false;
            e.WebView.CoreWebView2.Settings.IsGeneralAutofillEnabled = false;
        };
        Content = _pages;
    }

    protected override async void OnClosed(EventArgs e)
    {
        base.OnClosed(e);
        await _pages.DisposeAsync();
    }

    private void DarkTitleBar(bool dark)
    {
        const int useDarkMode = 20;
        var on = dark ? 1 : 0;
        _ = DwmSetWindowAttribute(new WindowInteropHelper(this).Handle, useDarkMode, ref on, sizeof(int));
    }

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(nint window, int attribute, ref int value, int size);
}
