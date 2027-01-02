namespace Amiki.Modules.Amy;

/// <summary>Seconds in words: "3h 5m", "45m", "under 1m".</summary>
public static class Duration
{
    public static string Text(int seconds)
    {
        if (seconds == 0) return "0m";
        if (seconds < 60) return "under 1m";
        var (hours, minutes) = (seconds / 3600, seconds % 3600 / 60);
        return hours == 0 ? $"{minutes}m" : minutes == 0 ? $"{hours}h" : $"{hours}h {minutes}m";
    }
}
