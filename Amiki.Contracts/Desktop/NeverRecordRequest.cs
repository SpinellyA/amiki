namespace Amiki.Contracts.Desktop;

/// <param name="Never">True also deletes what was recorded about it. False starts recording it again.</param>
public sealed record NeverRecordRequest(string Key, string Name, bool Never);
