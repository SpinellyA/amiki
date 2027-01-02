using MudBlazor;

namespace Amiki.Modules.Amy;

/// <summary>
/// Amy, Amiki's helper on the owner's PC: Amiki shows the pages (from Amiki.Ui, like Amy's own
/// window does), Amy does the work there.
/// </summary>
public static class AmyModule
{
    public static IServiceCollection AddAmyModule(this IServiceCollection services)
    {
        services.AddScoped<IAmyConnection, BrowserConnection>();
        services.AddScoped<ActivitySharing>();
        services.AddSingleton(new ModuleInfo(
            Name: "Amy",
            Icon: Icons.Material.Outlined.Computer,
            Href: "amy",
            Order: 90,
            Section: NavSection.Assistant,
            Background: typeof(ActivitySharer),
            OwnerOnly: true));
        return services;
    }
}
