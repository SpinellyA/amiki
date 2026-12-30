using System.Diagnostics;

namespace Amiki.Desktop.Files;

public sealed class WindowsFileOpener : IFileOpener
{
    public void Open(string path) => Process.Start(new ProcessStartInfo(path) { UseShellExecute = true })?.Dispose();
}
