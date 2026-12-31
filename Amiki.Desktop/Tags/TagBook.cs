using System.IO.Enumeration;
using Amiki.Contracts.Desktop;

namespace Amiki.Desktop.Tags;

/// <summary>
/// The secret folder's categories and tags, and which files have them. Methods that can refuse
/// return why, in words to show, or null when it's done.
/// </summary>
public sealed class TagBook
{
    private const string Generic = TagCategory.Generic;

    private readonly List<TagCategory> _categories;
    private readonly Dictionary<string, string> _tags;
    private readonly Dictionary<string, FileMarks> _files;

    public TagBook() : this(new([new(Generic, TagColor.Blue), new("artist", TagColor.Red)], new Dictionary<string, string>(), new Dictionary<string, FileMarks>())) { }

    public TagBook(TagBookContents saved)
    {
        _categories = [.. saved.Categories];
        _tags = new(saved.Tags);
        _files = new(saved.Files, StringComparer.OrdinalIgnoreCase);
    }

    public TagBookContents Contents => new(_categories, _tags, _files);

    public TagLibrary Library()
    {
        var used = _files.Values.SelectMany(f => f.Tags).CountBy(t => t).ToDictionary();
        return new([.. _categories], [.. _tags.Select(t => new Tag(t.Key, t.Value, used.GetValueOrDefault(t.Key)))
            .OrderByDescending(t => t.Files).ThenBy(t => t.Name, StringComparer.Ordinal)]);
    }

    public FileMarks Of(string path) => _files.GetValueOrDefault(path, FileMarks.None);

    /// <param name="text">See <see cref="TagWord"/>. Saying a category also moves a tag that already exists to it.</param>
    public string? Add(string path, string text)
    {
        var words = TagWord.Split(text).Select(w => TagWord.Read(w, IsCategory)).ToList();
        if (words.Count == 0) return "Type a tag first.";
        if (words.Select(w => TagName.Problem(w.Name)).FirstOrDefault(p => p is not null) is { } problem) return problem;

        foreach (var word in words) _tags[word.Name] = word.Category ?? _tags.GetValueOrDefault(word.Name, Generic);
        var marks = Of(path);
        Set(path, marks with { Tags = [.. marks.Tags.Union(words.Select(w => w.Name)).Order(StringComparer.Ordinal)] });
        return null;
    }

    /// <summary>Takes tags off one file. The tags themselves stay, for the next file.</summary>
    public void Remove(string path, string text)
    {
        var marks = Of(path);
        Set(path, marks with { Tags = [.. marks.Tags.Except(TagWord.Split(text))] });
    }

    public void Count(string path, bool up)
    {
        var marks = Of(path);
        Set(path, marks with { Count = up ? marks.Count + 1 : Math.Max(0, marks.Count - 1) });
    }

    public string? SetCategory(string tag, string category)
    {
        if (!_tags.ContainsKey(tag)) return "That tag isn't there any more.";
        if (!IsCategory(category)) return "That category isn't there any more.";
        _tags[tag] = category;
        return null;
    }

    public void DeleteTag(string tag)
    {
        _tags.Remove(tag);
        foreach (var path in _files.Where(f => f.Value.Tags.Contains(tag)).Select(f => f.Key).ToList()) Remove(path, tag);
    }

    /// <summary>Adds a category, or gives an existing one another color.</summary>
    public string? SaveCategory(TagCategory category)
    {
        category = category with { Name = TagName.Clean(category.Name) };
        if (TagName.CategoryProblem(category.Name) is { } problem) return problem;
        if (!Enum.IsDefined(category.Color)) return "Pick one of the colors.";
        var at = _categories.FindIndex(c => c.Name == category.Name);
        if (at < 0) _categories.Add(category);
        else _categories[at] = category;
        return null;
    }

    public string? DeleteCategory(string category)
    {
        if (category == Generic) return "Generic stays: it's what tags are when they're nothing else.";
        _categories.RemoveAll(c => c.Name == category);
        foreach (var tag in _tags.Where(t => t.Value == category).Select(t => t.Key).ToList()) _tags[tag] = Generic;
        return null;
    }

    /// <summary>
    /// A test for files that fit every word: "genshin_impact" has the tag, "-genshin_impact" doesn't,
    /// "genshin*" has one that starts like that, and "artist:*" has any artist.
    /// </summary>
    public Func<string, bool> Search(string query)
    {
        var words = TagWord.Split(query).Select(word => (Without: word.StartsWith('-'), Tags: Matching(word.TrimStart('-')))).ToList();
        return path => words.All(w => Of(path).Tags.Any(w.Tags.Contains) != w.Without);
    }

    public bool Knows(string path) => _files.ContainsKey(path);

    public void Forget(IEnumerable<string> paths)
    {
        foreach (var path in paths) _files.Remove(path);
    }

    /// <summary>For files that got another name. All at once, because one may take the name another just had.</summary>
    public void Rename(IReadOnlyDictionary<string, string> renamed)
    {
        var moving = renamed.Where(r => Knows(r.Key)).Select(r => (To: r.Value, Marks: Of(r.Key))).ToList();
        Forget(renamed.Keys);
        foreach (var (to, marks) in moving) _files.TryAdd(to, marks);
    }

    private bool IsCategory(string name) => _categories.Any(c => c.Name == name);

    private HashSet<string> Matching(string text)
    {
        var word = TagWord.Read(text, IsCategory);
        return [.. _tags.Where(t => (word.Category is null || t.Value == word.Category) && Fits(t.Key, word.Name)).Select(t => t.Key)];
    }

    private static bool Fits(string tag, string name) => name.Contains('*') ? FileSystemName.MatchesSimpleExpression(name, tag) : tag == name;

    private void Set(string path, FileMarks marks)
    {
        if (marks.Tags.Count == 0 && marks.Count == 0) _files.Remove(path);
        else _files[path] = marks;
    }
}
