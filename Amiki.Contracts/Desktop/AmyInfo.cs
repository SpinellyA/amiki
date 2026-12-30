namespace Amiki.Contracts.Desktop;

/// <summary>
/// Which Amy this is. Older and newer pages have to understand it, so only ever add to it.
/// </summary>
/// <param name="Run">Different every time she starts, so the page can tell she has restarted.</param>
/// <param name="UpdateProblem">Why the last update didn't work, or null.</param>
public sealed record AmyInfo(int Version, Guid Run, bool Updating = false, string? UpdateProblem = null);
