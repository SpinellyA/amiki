using Amiki.Desktop.Settings;
using Amiki.Modules.Amy;

namespace Amiki.Desktop.App;

/// <summary>Amy's own window: whoever is signed in to this PC may use it, and it knows her code already.</summary>
public sealed class WindowConnection(DesktopSettingsFile settings) : IAmyConnection
{
    public bool Allowed => true;

    public bool InAmysWindow => true;

    public ValueTask PrepareAsync() => ValueTask.CompletedTask;

    public ValueTask<string?> CodeAsync() => ValueTask.FromResult<string?>(settings.Read().Code);
}
