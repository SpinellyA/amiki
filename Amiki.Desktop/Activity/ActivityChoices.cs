using Amiki.Contracts.Desktop;

namespace Amiki.Desktop.Activity;

/// <summary>What you decided about activity. Never changed in place: each change makes a new one.</summary>
/// <param name="On">Off until you turn it on.</param>
/// <param name="Imported">Chrome's older history was already added once.</param>
/// <param name="Kinds">What each app or site is, by <see cref="Subject.Key"/>.</param>
public sealed record ActivityChoices(
    bool On,
    bool Imported,
    IReadOnlyDictionary<string, ActivityKind> Kinds,
    IReadOnlyList<PageRule> Rules,
    IReadOnlyList<ActivityName> Never)
{
    public static readonly ActivityChoices None = new(false, false, new Dictionary<string, ActivityKind>(), [], []);

    public bool Records(Subject subject) => Never.All(n => n.Key != subject.Key);

    public ActivityKind KindOf(string key) => Kinds.GetValueOrDefault(key);

    /// <summary>A page's own rule goes first, the newest one if several fit.</summary>
    public ActivityKind KindOf(string key, string page) =>
        Rules.LastOrDefault(r => r.Key == key && page.Contains(r.Words, StringComparison.OrdinalIgnoreCase))?.Kind ?? KindOf(key);

    public ActivityChoices Sort(string key, ActivityKind kind)
    {
        var kinds = new Dictionary<string, ActivityKind>(Kinds);
        if (kind == ActivityKind.Unsorted) kinds.Remove(key);
        else kinds[key] = kind;
        return this with { Kinds = kinds };
    }

    public ActivityChoices Sort(PageRule rule)
    {
        var others = Rules.Where(r => r.Key != rule.Key || !r.Words.Equals(rule.Words, StringComparison.OrdinalIgnoreCase));
        return this with { Rules = rule.Kind == ActivityKind.Unsorted ? [.. others] : [.. others, rule] };
    }

    public ActivityChoices Record(ActivityName name, bool never)
    {
        var others = Never.Where(n => n.Key != name.Key);
        return this with { Never = never ? [.. others, name] : [.. others] };
    }
}
