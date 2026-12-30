using MudBlazor;

namespace Amiki.Modules.Amy;

/// <summary>
/// Amy, Amiki's helper on the owner's PC: Amiki shows the pages, Amy (Amiki.Desktop) does the work
/// there. The secret folder is the first thing they do together; each new one gets its own page here.
/// </summary>
public static class AmyModule
{
    public static readonly IReadOnlyList<Amiki.Components.ViewSwitch.View> Views =
    [
        new("Amy", "amy"),
        new("Secret folder", "amy/secret"),
        new("Downloads", "amy/downloads"),
    ];

    public static IServiceCollection AddAmyModule(this IServiceCollection services)
    {
        services.AddSingleton<DesktopHelper>();
        services.AddScoped<EncryptionActions>();
        services.AddSingleton(new ModuleInfo(
            Name: "Amy",
            Icon: Icons.Material.Outlined.Computer,
            Href: "amy",
            Order: 90,
            Section: NavSection.Assistant,
            OwnerOnly: true));
        return services;
    }
}
