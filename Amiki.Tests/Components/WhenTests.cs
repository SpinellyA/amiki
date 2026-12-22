using Amiki.Components;

namespace Amiki.Tests.Components;

public class WhenTests
{
    [Fact]
    public void Recent_days_read_as_words()
    {
        Assert.Equal("today", When.InSentence(DateTime.Today));
        Assert.Equal("yesterday", When.InSentence(DateTime.Today.AddDays(-1)));
    }

    [Fact]
    public void This_week_uses_the_weekday_with_its_capital()
    {
        var day = DateTime.Today.AddDays(-3);

        Assert.Equal($"on {day:dddd}", When.InSentence(day));
    }

    [Fact]
    public void Older_days_use_the_date()
    {
        var day = DateTime.Today.AddDays(-40);

        Assert.Equal($"on {day:MMM d}", When.InSentence(day));
    }
}