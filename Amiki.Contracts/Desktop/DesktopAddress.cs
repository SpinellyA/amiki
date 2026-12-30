namespace Amiki.Contracts.Desktop;

/// <summary>Where Amiki (in your browser) finds the desktop helper on the same PC, and how she proves it's her.</summary>
public static class DesktopAddress
{
    public const int Port = 47819;
    public const string Url = "http://127.0.0.1:47819/";

    /// <summary>Carries the private code the helper made up when it was first started.</summary>
    public const string CodeHeader = "X-Amiki-Desktop-Code";
}
