namespace Amiki.Desktop.Settings;

/// <param name="Code">The private code Amiki must send with every request.</param>
/// <param name="FolderId">Written inside the secret folder too, so another folder at the same path is noticed.</param>
public sealed record DesktopSettings(string Code, string? FolderPath = null, Guid? FolderId = null);
