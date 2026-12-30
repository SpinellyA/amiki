namespace Amiki.Desktop.Updates;

public interface IUpdateScript
{
    /// <summary>
    /// Builds and installs the newest Amy from the code on this PC. When that works, this Amy is
    /// stopped and never sees the end of it. Otherwise returns what went wrong.
    /// </summary>
    Task<string?> RunAsync();
}
