namespace Amiki.Desktop.Files;

/// <summary>Opens a folder in File Explorer, or a file in whatever program you use for it.</summary>
public interface IFileOpener
{
    void Open(string path);
}
