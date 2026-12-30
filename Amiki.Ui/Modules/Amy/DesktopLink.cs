namespace Amiki.Modules.Amy;

/// <summary>Whether this browser can talk to Amy on this PC.</summary>
public enum DesktopLink
{
    Checking,
    /// <summary>Nothing answered: not installed, not running, or blocked by the browser.</summary>
    NotFound,
    /// <summary>She's there, but this browser doesn't have her code.</summary>
    NeedsCode,
    Connected,
}
