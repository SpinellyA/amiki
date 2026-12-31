using Amiki.Contracts.Desktop;

namespace Amiki.Desktop.Tags;

/// <summary>A <see cref="TagBook"/> as it's saved.</summary>
/// <param name="Tags">Each tag's category.</param>
/// <param name="Files">By path, as listed.</param>
public sealed record TagBookContents(
    IReadOnlyList<TagCategory> Categories, IReadOnlyDictionary<string, string> Tags, IReadOnlyDictionary<string, FileMarks> Files);
