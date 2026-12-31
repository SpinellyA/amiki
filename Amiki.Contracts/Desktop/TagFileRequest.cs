namespace Amiki.Contracts.Desktop;

/// <param name="Path">The file in the secret folder, as listed.</param>
/// <param name="Tags">One or more, with spaces between: "genshin_impact artist:someone".</param>
public sealed record TagFileRequest(string Path, string Tags);
