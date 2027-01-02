namespace Amiki.Contracts.Desktop;

/// <summary>Where your time on this PC went.</summary>
/// <param name="On">Whether Amy is counting right now.</param>
/// <param name="Days">Every day asked for, also the ones with nothing.</param>
/// <param name="Items">Apps and sites over all those days, most time first.</param>
/// <param name="Never">What Amy was told not to record.</param>
public sealed record ActivityReport(
    bool On,
    IReadOnlyList<ActivityDay> Days,
    IReadOnlyList<ActivityItem> Items,
    IReadOnlyList<PageRule> Rules,
    IReadOnlyList<ActivityName> Never)
{
    /// <summary>Days older than this are deleted.</summary>
    public const int KeepDays = 90;
}
