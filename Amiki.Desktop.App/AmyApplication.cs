using System.Windows;
using Amiki.Desktop.Activity;
using Amiki.Desktop.Settings;
using Amiki.Desktop.Updates;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;

namespace Amiki.Desktop.App;

/// <summary>
/// Runs everything that is Amy: the part that answers Amiki, the tray icon and the window.
/// Closing the window leaves the rest running; Quit in the tray menu ends it all.
/// </summary>
public sealed class AmyApplication : Application, IWindowState
{
    private readonly DesktopSettingsFile _settings;
    private readonly AmikiWebsite _website;
    private readonly bool _startHidden;
    private readonly WebApplication _host;
    private readonly RegisteredWaitHandle _startedAgain;
    private TrayIcon? _tray;
    private AmyWindow? _window;
    private bool _saidStillHere;

    /// <param name="show">Set when Amy is started a second time.</param>
    public AmyApplication(DesktopOptions options, DesktopSettingsFile settings, WaitHandle show, bool startHidden)
    {
        (_settings, _startHidden, _website) = (settings, startHidden, new AmikiWebsite(options, settings));
        ShutdownMode = ShutdownMode.OnExplicitShutdown;
        _host = DesktopHost.Build(options, settings, services => services
            .AddSingleton<IWindowState>(this)
            .AddSingleton<IIncognitoCheck, ChromeToolbar>());
        // On another thread: the host waits for work that would otherwise want this one.
        Task.Run(() => _host.StartAsync()).GetAwaiter().GetResult();
        _startedAgain = ThreadPool.RegisterWaitForSingleObject(show, (_, _) => Dispatcher.BeginInvoke(ShowWindow), null, Timeout.Infinite, executeOnlyOnce: false);
    }

    public bool IsOpen { get; private set; }

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        _tray = new TrayIcon(_host.Services, _website, ShowWindow, Shutdown);
        if (!_startHidden) ShowWindow();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _startedAgain.Unregister(null);
        _tray?.Dispose();
        // Pauses an encryption, locks the secret folder and clears temporary copies.
        Task.Run(() => _host.StopAsync()).GetAwaiter().GetResult();
        base.OnExit(e);
    }

    private void ShowWindow()
    {
        if (_window is null)
        {
            _window = new AmyWindow(_settings, _website);
            _window.Closed += (_, _) => WindowClosed();
            IsOpen = true;
            _window.Show();
        }
        if (_window.WindowState == WindowState.Minimized) _window.WindowState = WindowState.Normal;
        _window.Activate();
    }

    private void WindowClosed()
    {
        (_window, IsOpen) = (null, false);
        if (_saidStillHere) return;
        _saidStillHere = true;
        _tray?.Say("Amy is still running", "She's down here. Right-click her to lock the secret folder or quit.");
    }
}
