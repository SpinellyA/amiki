namespace Amiki.Contracts.Desktop;

/// <summary>Seconds spent, split by kind.</summary>
public sealed record ActivityTime(int Productive = 0, int Neutral = 0, int Brainrot = 0, int Unsorted = 0)
{
    public int Total => Productive + Neutral + Brainrot + Unsorted;

    /// <summary>
    /// How much was productive, from 0 to 100, counting only productive and brainrot time.
    /// Null when there's neither.
    /// </summary>
    public int? ProductivePercent =>
        Productive + Brainrot == 0 ? null : (int)Math.Round(100.0 * Productive / (Productive + Brainrot));

    public int Of(ActivityKind kind) => kind switch
    {
        ActivityKind.Productive => Productive,
        ActivityKind.Neutral => Neutral,
        ActivityKind.Brainrot => Brainrot,
        _ => Unsorted,
    };

    public ActivityTime Plus(ActivityKind kind, int seconds) => kind switch
    {
        ActivityKind.Productive => this with { Productive = Productive + seconds },
        ActivityKind.Neutral => this with { Neutral = Neutral + seconds },
        ActivityKind.Brainrot => this with { Brainrot = Brainrot + seconds },
        _ => this with { Unsorted = Unsorted + seconds },
    };

    public static ActivityTime operator +(ActivityTime a, ActivityTime b) =>
        new(a.Productive + b.Productive, a.Neutral + b.Neutral, a.Brainrot + b.Brainrot, a.Unsorted + b.Unsorted);
}
