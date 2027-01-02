namespace Amiki.Contracts.Desktop;

/// <summary>Says what an app or site is, for every day, past ones too.</summary>
public sealed record SortActivityRequest(string Key, ActivityKind Kind);
