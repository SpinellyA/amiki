namespace Amiki.Desktop.Updates;

/// <summary>Whether Amy's window is on screen, so an update can bring it back afterwards.</summary>
public interface IWindowState
{
    bool IsOpen { get; }
}
