using Amiki.Contracts.Desktop;

namespace Amiki.Modules.Amy;

/// <summary>The kinds in the order they're always shown, and the style that colors each.</summary>
public static class ActivityKinds
{
    public static readonly IReadOnlyList<ActivityKind> All =
        [ActivityKind.Productive, ActivityKind.Neutral, ActivityKind.Brainrot, ActivityKind.Unsorted];

    /// <summary>The ones you can choose.</summary>
    public static readonly IReadOnlyList<ActivityKind> Choices = [.. All.Take(3)];

    public static string Style(ActivityKind kind) => $"kind-{kind.ToString().ToLowerInvariant()}";

    /// <summary>"Productive 3h, Brainrot 40m", for tooltips and screen readers.</summary>
    public static string Describe(ActivityTime time) => time.Total == 0
        ? "Nothing recorded"
        : string.Join(", ", All.Where(k => time.Of(k) > 0).Select(k => $"{k} {Duration.Text(time.Of(k))}"));
}
