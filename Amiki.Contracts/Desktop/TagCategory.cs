namespace Amiki.Contracts.Desktop;

/// <summary>A kind of tag, like "artist". It gives its tags their color.</summary>
public sealed record TagCategory(string Name, TagColor Color)
{
    /// <summary>What a tag is until you say otherwise. Can't be deleted.</summary>
    public const string Generic = "generic";
}
