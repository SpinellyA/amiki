namespace Amiki.Contracts.Desktop;

/// <summary>How tags and categories are written: small letters and no spaces, like "genshin_impact".</summary>
public static class TagName
{
    public const int MaxLength = 100;

    /// <summary>One spelling per name: "Genshin Impact" becomes "genshin_impact".</summary>
    public static string Clean(string? name) =>
        string.Join('_', (name ?? "").ToLowerInvariant().Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));

    /// <summary>Why a cleaned name can't be a tag, or null when it can. "-" and "*" mean something in a search.</summary>
    public static string? Problem(string name) =>
        name.Length == 0 ? "Type a name first."
        : name.Length > MaxLength ? $"Keep it under {MaxLength} characters."
        : name.StartsWith('-') ? $"\"{name}\" can't start with a minus."
        : name.IndexOfAny(['*', ',']) >= 0 ? $"\"{name}\" can't have a * or a comma in it."
        : null;

    /// <summary>The same for a category, which also can't have the ":" that comes after it in "artist:someone".</summary>
    public static string? CategoryProblem(string name) =>
        name.Contains(':') ? "A category can't have a : in it." : Problem(name);
}
