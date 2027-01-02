namespace Amiki.Desktop.Activity;

/// <summary>What's in front on the screen at one moment.</summary>
/// <param name="Program">File name of the program, like "chrome.exe".</param>
/// <param name="Name">What the program calls itself, like "Google Chrome".</param>
/// <param name="Title">The window's title. Only ever used for Chrome, to find the site.</param>
/// <param name="Idle">How long since the mouse or keyboard was touched.</param>
/// <param name="KeptOn">A program is keeping the screen on, which is what a playing video does.</param>
public sealed record ScreenMoment(string Program, string Name, string Title, bool Incognito, TimeSpan Idle, bool KeptOn)
{
    private static readonly TimeSpan StillHere = TimeSpan.FromMinutes(3);

    // A forgotten playlist shouldn't count all night.
    private static readonly TimeSpan LongestVideo = TimeSpan.FromHours(2);

    public bool IsChrome => Program.Equals("chrome.exe", StringComparison.OrdinalIgnoreCase);

    /// <summary>Nobody seems to be looking.</summary>
    public bool Away => Idle > (KeptOn ? LongestVideo : StillHere);
}
