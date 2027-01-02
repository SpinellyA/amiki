using System.Net;
using Amiki.Desktop.Activity;
using Amiki.Desktop.Encryption;
using Amiki.Desktop.Files;
using Amiki.Desktop.Security;
using Amiki.Desktop.Settings;
using Amiki.Desktop.Tags;
using Amiki.Desktop.Thumbnails;
using Amiki.Desktop.Updates;

namespace Amiki.Desktop;

/// <summary>
/// Puts Amy together. A new ability is a new folder with its own endpoints, mapped here;
/// all of them sit behind <see cref="RequestGuard"/>.
/// </summary>
public static class DesktopHost
{
    /// <param name="add">The window adds itself here; tests swap in their own folders and file opener.</param>
    public static WebApplication Build(DesktopOptions options, DesktopSettingsFile settings, Action<IServiceCollection> add)
    {
        var builder = WebApplication.CreateSlimBuilder(new WebApplicationOptions { ContentRootPath = AppContext.BaseDirectory });
        builder.Logging.SetMinimumLevel(LogLevel.Warning);
        // Loopback: other devices, even on the same Wi-Fi, can't connect.
        builder.WebHost.ConfigureKestrel(kestrel => kestrel.Listen(IPAddress.Loopback, options.Port));

        builder.Services.AddSingleton(options);
        builder.Services.AddSingleton(settings);
        builder.Services.AddSingleton(ProtectedPlaces.OnThisPc());
        builder.Services.AddSingleton<FolderRules>();
        builder.Services.AddSingleton<SecretFolder>();
        builder.Services.AddSingleton(TimeProvider.System);
        builder.Services.AddSingleton<KeyFiles>();
        builder.Services.AddSingleton<ViewTickets>();
        builder.Services.AddSingleton<TemporaryCopies>();
        builder.Services.AddSingleton<Vault>();
        builder.Services.AddSingleton<FolderTags>();
        builder.Services.AddSingleton<EncryptionJob>();
        builder.Services.AddSingleton<AutoLock>();
        builder.Services.AddHostedService(services => services.GetRequiredService<AutoLock>());
        builder.Services.AddSingleton<Places>();
        builder.Services.AddSingleton<FileMover>();
        builder.Services.AddSingleton<Updater>();
        builder.Services.AddSingleton<IUpdateScript, InstallerScript>();
        builder.Services.AddSingleton<IFileOpener, WindowsFileOpener>();
        if (OperatingSystem.IsWindows()) builder.Services.AddSingleton<IThumbnailMaker, WindowsThumbnailMaker>();
        builder.Services.AddSingleton<WebPages>();
        builder.Services.AddSingleton<ActivityLog>();
        builder.Services.AddSingleton<ActivityChoicesFile>();
        builder.Services.AddSingleton<ActivityReports>();
        builder.Services.AddSingleton<HistoryImport>();
        builder.Services.AddSingleton<ActivityRecorder>();
        builder.Services.AddHostedService(services => services.GetRequiredService<ActivityRecorder>());
        builder.Services.AddSingleton<IBrowserHistory>(services =>
            new ChromeHistory(options.ChromeData ?? ChromeHistory.DefaultFolder, services.GetRequiredService<ILogger<ChromeHistory>>()));
        if (OperatingSystem.IsWindows()) builder.Services.AddSingleton<IScreen, WindowsScreen>();
        add(builder.Services);

        var app = builder.Build();
        app.UseMiddleware<RequestGuard>();
        app.MapFiles();
        app.MapTags();
        app.MapEncryption();
        app.MapActivity();
        app.MapUpdates();
        return app;
    }
}
