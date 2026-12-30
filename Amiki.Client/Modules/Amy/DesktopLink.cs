namespace Amiki.Modules.Amy;

/// <summary>Whether this browser can talk to the helper on this PC.</summary>
public enum DesktopLink
{
    Checking,
    /// <summary>Nothing answered: not installed, not running, or blocked by the browser.</summary>
    NotFound,
    /// <summary>It's there, but this browser doesn't have its code.</summary>
    NeedsCode,
    Connected,
}
