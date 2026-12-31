using Amiki.Contracts.Desktop;

namespace Amiki.Modules.Amy;

/// <summary>Ways to finish the last word of what you're typing in a tag field.</summary>
public static class TagSuggestions
{
    private const int Most = 10;

    /// <summary>
    /// Whole lines to put in the field. What you typed comes first, so pressing Enter never picks a
    /// tag you didn't mean.
    /// </summary>
    public static IReadOnlyList<string> For(string? text, TagLibrary library)
    {
        var typed = (text ?? "").TrimStart().ToLowerInvariant();
        var before = typed[..(typed.LastIndexOf(' ') + 1)];
        var word = typed[before.Length..];
        var name = NameIn(word, library);
        var lead = word[..^name.Length];
        var category = lead.Trim('-', ':');

        var found = library.Tags
            .Where(t => t.Name.Contains(name, StringComparison.Ordinal) && (category.Length == 0 || t.Category == category))
            .OrderByDescending(t => t.Name.StartsWith(name, StringComparison.Ordinal)).ThenByDescending(t => t.Files)
            .Take(Most).Select(t => before + lead + t.Name);
        return [.. found.Prepend(typed.TrimEnd()).Where(line => line.Length > 0).Distinct()];
    }

    /// <summary>The tag in a word, without the "-" of a search or a category like "artist:".</summary>
    public static string NameIn(string word, TagLibrary library)
    {
        var name = word.TrimStart('-');
        var colon = name.IndexOf(':');
        return colon > 0 && library.Categories.Any(c => c.Name == name[..colon]) ? name[(colon + 1)..] : name;
    }

    public static string LastWord(string line) => line[(line.LastIndexOf(' ') + 1)..];
}
