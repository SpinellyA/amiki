using Amiki.Modules.Amy;

namespace Amiki.Tests.Desktop;

public sealed class ActivityPeriodTests
{
    private static readonly DateOnly Saturday = new(2027, 1, 2);

    [Fact]
    public void Weeks_run_monday_to_sunday()
    {
        var week = ActivityPeriod.Week(Saturday);

        Assert.Equal((new DateOnly(2026, 12, 28), new DateOnly(2027, 1, 3)), (week.From, week.To));
        Assert.Equal(week, ActivityPeriod.Week(week.To));
        Assert.Equal(week.To.AddDays(1), week.Next.From);
    }

    [Fact]
    public void Periods_are_named()
    {
        Assert.Equal("Today", ActivityPeriod.Day(Saturday).Label(Saturday));
        Assert.Equal("Yesterday", ActivityPeriod.Day(Saturday).Previous.Label(Saturday));
        Assert.Equal("This week", ActivityPeriod.Week(Saturday).Label(Saturday));
        Assert.Equal("Dec 21 – Dec 27", ActivityPeriod.Week(Saturday).Previous.Label(Saturday));
    }

    [Theory]
    [InlineData(0, "0m")]
    [InlineData(59, "under 1m")]
    [InlineData(2700, "45m")]
    [InlineData(3600, "1h")]
    [InlineData(11100, "3h 5m")]
    public void Durations_read_naturally(int seconds, string text) => Assert.Equal(text, Duration.Text(seconds));
}
