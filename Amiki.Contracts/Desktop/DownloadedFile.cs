namespace Amiki.Contracts.Desktop;

/// <summary>A file sitting in the Downloads folder.</summary>
public sealed record DownloadedFile(string Name, long Bytes, DateTime ChangedAt);
