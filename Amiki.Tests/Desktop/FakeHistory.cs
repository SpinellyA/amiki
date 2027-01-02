using Amiki.Desktop.Activity;

namespace Amiki.Tests.Desktop;

public sealed class FakeHistory : IBrowserHistory
{
    public Dictionary<string, string> Pages { get; } = [];
    public List<PageVisit> Made { get; } = [];

    public IReadOnlyDictionary<string, string> RecentPages() => Pages;

    public IReadOnlyList<PageVisit> Visits(DateTimeOffset since) => [.. Made.Where(v => v.At >= since).OrderBy(v => v.At)];
}
