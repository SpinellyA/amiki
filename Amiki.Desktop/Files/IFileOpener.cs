namespace Amiki.Desktop.Files;

public interface IFileOpener
{
    /// <summary>Opens a folder in File Explorer, or a file in whatever program you use for it.</summary>
    void Open(string path);

    /// <summary>Shows a file in its folder, selected, without opening it.</summary>
    void Show(string path);
}
