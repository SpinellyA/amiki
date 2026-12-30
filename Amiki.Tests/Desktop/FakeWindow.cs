using Amiki.Desktop.Updates;

namespace Amiki.Tests.Desktop;

public sealed class FakeWindow : IWindowState
{
    public bool IsOpen { get; set; }
}
