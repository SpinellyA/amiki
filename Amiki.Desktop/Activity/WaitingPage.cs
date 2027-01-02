namespace Amiki.Desktop.Activity;

/// <summary>Time on a Chrome page whose site isn't looked up yet: Chrome writes its history down a little late.</summary>
public sealed class WaitingPage(DateTimeOffset since)
{
    public DateTimeOffset Since { get; } = since;
    public double Seconds { get; set; }
}
