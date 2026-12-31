namespace Amiki.Contracts.Desktop;

/// <param name="Up">False takes one off again, after a wrong click.</param>
public sealed record CountFileRequest(string Path, bool Up = true);
