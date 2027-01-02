namespace Amiki.Desktop.Activity;

public interface IBrowserHistory
{
    /// <summary>Addresses of recent pages by <see cref="PageTitle.Clean">cleaned</see> title. Pages sharing a title give the latest one.</summary>
    IReadOnlyDictionary<string, string> RecentPages();

    /// <summary>Visits made on this PC, oldest first.</summary>
    IReadOnlyList<PageVisit> Visits(DateTimeOffset since);
}
