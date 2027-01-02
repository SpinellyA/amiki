namespace Amiki.Desktop.Activity;

/// <summary>One app or site on one day.</summary>
/// <param name="Pages">Seconds by page title. Time without a title is under "".</param>
public sealed record RecordedItem(string Name, Dictionary<string, double> Pages);
