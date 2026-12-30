using System.Diagnostics;

namespace Amiki.Desktop.Files;

public sealed class WindowsFileOpener : IFileOpener
{
    public void Open(string path) => Process.Start(new ProcessStartInfo(path) { UseShellExecute = true })?.Dispose();

    // Quotes can't appear in a Windows file name, so the path can't add options of its own.
    public void Show(string path) => Process.Start(new ProcessStartInfo("explorer.exe", $"/select,\"{path}\""))?.Dispose();
}
