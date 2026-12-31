using MudBlazor;

namespace Amiki.Modules.Grades;

public static class GradesModule
{
    public static IServiceCollection AddGradesModule(this IServiceCollection services)
    {
        services.AddSingleton<GradesStore>();
        services.AddSingleton<Amiki.Data.IRemoteStore>(sp => sp.GetRequiredService<GradesStore>());
        services.AddScoped<GradesActions>();
        services.AddSingleton(new ModuleInfo(
            Name: "Grades",
            Icon: Icons.Material.Outlined.School,
            Href: "grades",
            Order: 37,
            Section: NavSection.Track,
            Widgets: [new(typeof(GradesWidget), 5)]));
        return services;
    }
}
