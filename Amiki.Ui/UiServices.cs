using Amiki.Data;
using Amiki.Modules.Amy;
using Microsoft.Extensions.DependencyInjection;
using MudBlazor.Services;

namespace Amiki;

/// <summary>What the shared pages need, wherever they're shown.</summary>
public static class UiServices
{
    /// <summary>The place showing them adds its own <see cref="IDeviceStorage"/> and <see cref="IAmyConnection"/>.</summary>
    public static IServiceCollection AddAmikiUi(this IServiceCollection services)
    {
        services.AddMudServices(config =>
        {
            config.SnackbarConfiguration.PositionClass = MudBlazor.Defaults.Classes.Position.BottomLeft;
            // About 4.5 seconds on screen in total: long enough to hit Undo, short enough to get out of the way.
            config.SnackbarConfiguration.VisibleStateDuration = 4000;
            config.SnackbarConfiguration.ShowTransitionDuration = 200;
            config.SnackbarConfiguration.HideTransitionDuration = 300;
            // MudBlazor keeps snackbars with a button (our "Undo") open until clicked unless told otherwise.
            config.SnackbarConfiguration.RequireInteraction = false;
        });
        services.AddSingleton<DevicePreferences>();
        services.AddScoped<DesktopHelper>();
        services.AddScoped<EncryptionActions>();
        return services;
    }
}
