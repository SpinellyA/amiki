namespace Amiki.Application.Assistant.Tools;

/// <summary>Finds the item meant by a few words of its name. Several close matches go back to her, so she asks you which one.</summary>
public static class NamedMatch
{
    private const int MaxListed = 10;

    /// <param name="what">What these are, for the message to her: "open task".</param>
    public static T Find<T>(string words, IReadOnlyList<T> items, Func<T, string> name, string what)
    {
        var exact = items.Where(i => string.Equals(name(i), words, StringComparison.OrdinalIgnoreCase)).ToList();
        var matches = exact.Count > 0 ? exact : items.Where(i => name(i).Contains(words, StringComparison.OrdinalIgnoreCase)).ToList();
        return matches.Count switch
        {
            1 => matches[0],
            0 when items.Count == 0 => throw new ToolException($"There's no {what} to choose from."),
            0 => throw new ToolException($"No {what} matches '{words}'. There are: {List(items)}."),
            _ => throw new ToolException($"More than one {what} matches '{words}': {List(matches)}. Ask the user which one."),
        };

        string List(IEnumerable<T> some) => string.Join("; ", some.Take(MaxListed).Select(name));
    }
}
