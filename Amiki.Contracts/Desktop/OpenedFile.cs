namespace Amiki.Contracts.Desktop;

/// <param name="OnlyShown">True when it wasn't opened, just shown in its folder: Amy doesn't run programs.</param>
public sealed record OpenedFile(string Name, bool OnlyShown = false);
