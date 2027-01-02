namespace Amiki.Modules.Amy;

/// <summary>The day, or the Monday-to-Sunday week, that the Activity page shows.</summary>
public readonly record struct ActivityPeriod(DateOnly From, bool IsWeek)
{
    public DateOnly To => IsWeek ? From.AddDays(6) : From;

    public ActivityPeriod Previous => this with { From = From.AddDays(IsWeek ? -7 : -1) };
    public ActivityPeriod Next => this with { From = From.AddDays(IsWeek ? 7 : 1) };

    public static ActivityPeriod Day(DateOnly day) => new(day, false);

    public static ActivityPeriod Week(DateOnly day) => new(day.AddDays(-(((int)day.DayOfWeek + 6) % 7)), true);

    public bool Contains(DateOnly day) => day >= From && day <= To;

    public string Label(DateOnly today)
    {
        if (IsWeek) return Contains(today) ? "This week" : $"{From:MMM d} – {To:MMM d}";
        return (today.DayNumber - From.DayNumber) switch
        {
            0 => "Today",
            1 => "Yesterday",
            _ => $"{From:ddd, MMM d}",
        };
    }
}
