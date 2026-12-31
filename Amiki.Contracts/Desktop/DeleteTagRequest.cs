namespace Amiki.Contracts.Desktop;

/// <summary>Deletes a tag and takes it off every file. The files stay.</summary>
public sealed record DeleteTagRequest(string Tag);
