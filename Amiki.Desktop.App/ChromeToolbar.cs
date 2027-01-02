using System.Runtime.InteropServices;
using System.Windows.Automation;
using Amiki.Desktop.Activity;

namespace Amiki.Desktop.App;

/// <summary>
/// An Incognito window says so on the button where your profile picture usually is. Looked up once
/// per window. Here and not in Amiki.Desktop because reading another window's buttons comes with WPF.
/// </summary>
public sealed class ChromeToolbar : IIncognitoCheck
{
    private static readonly PropertyCondition ProfileButton = new(AutomationElement.ClassNameProperty, "AvatarToolbarButton");

    private readonly Dictionary<nint, bool> _windows = [];

    public bool IsIncognito(nint chromeWindow)
    {
        if (_windows.TryGetValue(chromeWindow, out var known)) return known;
        try
        {
            // Missing while a video fills the screen: then it's asked again next time.
            if (AutomationElement.FromHandle(chromeWindow).FindFirst(TreeScope.Descendants, ProfileButton) is not { } button) return false;
            return _windows[chromeWindow] = button.Current.Name.StartsWith("Incognito", StringComparison.OrdinalIgnoreCase);
        }
        catch (Exception ex) when (ex is ElementNotAvailableException or COMException or InvalidOperationException) { return false; }
    }
}
