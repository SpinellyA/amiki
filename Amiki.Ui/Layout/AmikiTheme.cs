using MudBlazor;

namespace Amiki.Layout;

/// <summary>Colors, font and corners, the same on the website and in Amy's window.</summary>
public static class AmikiTheme
{
    public static readonly MudTheme Theme = new()
    {
        PaletteLight = new PaletteLight
        {
            Primary = "#5B4BDB",
            // Dark enough to read as text on white; MudBlazor's defaults are meant for fills.
            Success = "#1A7F4B",
            Warning = "#9A5700",
            Error = "#C92A2A",
            Info = "#1769AA",
            Background = "#F6F7FB",
            Surface = "#FFFFFF",
            AppbarBackground = "#F6F7FB",
            AppbarText = "#1B1D23",
            DrawerBackground = "#F6F7FB",
            TextPrimary = "#1B1D23",
            TextSecondary = "#5F6472",
            LinesDefault = "#E3E5EC",
        },
        PaletteDark = new PaletteDark
        {
            Primary = "#8E80FF",
            PrimaryContrastText = "#0E1014",
            Background = "#0E1014",
            Surface = "#15181E",
            AppbarBackground = "#0E1014",
            AppbarText = "#E7E9EE",
            DrawerBackground = "#0E1014",
            DrawerText = "#C9CCD4",
            TextPrimary = "#E7E9EE",
            TextSecondary = "#8C91A0",
            LinesDefault = "#242832",
            ActionDefault = "#9AA0AE",
        },
        Typography = new Typography
        {
            Default = new DefaultTypography { FontFamily = ["Inter", "system-ui", "sans-serif"] },
        },
        LayoutProperties = new LayoutProperties { DefaultBorderRadius = "10px" },
    };
}
