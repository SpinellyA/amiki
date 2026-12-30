namespace Amiki.Desktop.Updates;

public interface IUpdateScript
{
    /// <summary>
    /// Builds and installs the newest Amy from the code on this PC. When that works, this Amy is
    /// stopped and never sees the end of it. Otherwise returns what went wrong.
    /// </summary>
    /// <param name="showWindow">Open the new Amy's window, because this one's was open.</param>
    Task<string?> RunAsync(bool showWindow);
}
