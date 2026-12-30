using MudBlazor;

namespace Amiki.Modules.Amy;

/// <summary>The owner's control panel for files on their own PC, through the desktop helper (Amiki.Desktop).</summary>
public static class AmyModule
{
    public static IServiceCollection AddAmyModule(this IServiceCollection services)
    {
        services.AddSingleton<DesktopHelper>();
        services.AddSingleton(new ModuleInfo(
            Name: "Amy",
            Icon: Icons.Material.Outlined.Key,
            Href: "amy",
            Order: 90,
            Section: NavSection.Tools,
            OwnerOnly: true));
        return services;
    }
}
