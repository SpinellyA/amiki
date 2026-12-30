using Amiki.Desktop.Files;

namespace Amiki.Tests.Desktop;

/// <summary>Remembers what would have been opened, so tests never pop up windows.</summary>
public sealed class RecordingOpener : IFileOpener
{
    public List<string> Opened { get; } = [];
    public List<string> Shown { get; } = [];

    public void Open(string path) => Opened.Add(path);

    public void Show(string path) => Shown.Add(path);
}
