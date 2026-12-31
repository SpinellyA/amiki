namespace Amiki.Desktop.Tags;

/// <summary>One word you typed: "genshin_impact", or "artist:someone" to say what kind of tag it is.</summary>
/// <param name="Category">Null when it wasn't said.</param>
public sealed record TagWord(string? Category, string Name)
{
    /// <summary>
    /// Only an existing category counts as one, so a tag like "re:zero" stays whole.
    /// </summary>
    public static TagWord Read(string word, Func<string, bool> isCategory)
    {
        var colon = word.IndexOf(':');
        return colon > 0 && isCategory(word[..colon]) ? new(word[..colon], word[(colon + 1)..]) : new(null, word);
    }

    public static string[] Split(string? text) => (text ?? "").ToLowerInvariant().Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
}
