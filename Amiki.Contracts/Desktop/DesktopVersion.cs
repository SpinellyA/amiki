namespace Amiki.Contracts.Desktop;

/// <summary>
/// Built into both Amiki's pages and Amy, so they can tell when they don't match. Raise it by one
/// with every change to Amiki.Desktop or to what the two send each other.
/// </summary>
public static class DesktopVersion
{
    public const int Current = 1;
}
