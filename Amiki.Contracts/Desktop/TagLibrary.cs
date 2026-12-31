namespace Amiki.Contracts.Desktop;

/// <summary>Every category and tag of the secret folder, the most used tags first.</summary>
public sealed record TagLibrary(IReadOnlyList<TagCategory> Categories, IReadOnlyList<Tag> Tags);
