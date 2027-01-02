using Amiki.Desktop.Activity;

namespace Amiki.Tests.Desktop;

public sealed class FakeScreen : IScreen
{
    public ScreenMoment? Now { get; set; }

    public ScreenMoment? Look() => Now;

    public void Show(string program, string title = "", bool incognito = false, TimeSpan idle = default, bool keptOn = false) =>
        Now = new(program, program, title, incognito, idle, keptOn);

    public void ShowChrome(string title, bool incognito = false) => Show("chrome.exe", $"{title} - Google Chrome", incognito);
}
