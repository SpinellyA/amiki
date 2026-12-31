namespace Amiki.Contracts.Desktop;

/// <summary>What you added to a file: its tags, and the number you click up.</summary>
public sealed record FileMarks(IReadOnlyList<string> Tags, int Count)
{
    public static readonly FileMarks None = new([], 0);
}
