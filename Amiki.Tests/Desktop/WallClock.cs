namespace Amiki.Tests.Desktop;

/// <summary>A date and time that only moves when told to, eight hours ahead of UTC like Manila.</summary>
public sealed class WallClock(DateTime start) : TimeProvider
{
    private static readonly TimeZoneInfo Zone = TimeZoneInfo.CreateCustomTimeZone("test", TimeSpan.FromHours(8), "test", "test");

    private DateTimeOffset _now = new(start, TimeSpan.FromHours(8));

    public override TimeZoneInfo LocalTimeZone => Zone;

    public override DateTimeOffset GetUtcNow() => _now.ToUniversalTime();

    public void Advance(TimeSpan by) => _now += by;
}
