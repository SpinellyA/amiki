using System.Text.RegularExpressions;

namespace Amiki.Desktop.Activity;

/// <summary>Makes the same page read the same in Chrome's window and in its history.</summary>
public static partial class PageTitle
{
    private const string WindowEnding = " - Google Chrome";

    /// <summary>"(3) Inbox - Google Chrome" becomes "Inbox": the count of new things keeps changing.</summary>
    public static string Clean(string title)
    {
        var end = title.LastIndexOf(WindowEnding, StringComparison.Ordinal);
        if (end >= 0) title = title[..end];
        return UnreadCount().Replace(title, "").Trim();
    }

    [GeneratedRegex(@"^\s*\(\d+\+?\)\s+")]
    private static partial Regex UnreadCount();
}
