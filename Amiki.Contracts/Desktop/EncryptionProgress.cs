namespace Amiki.Contracts.Desktop;

/// <summary>How far a long run over the secret folder is, or how the last one ended.</summary>
/// <param name="SecondsLeft">A guess from the speed so far, or null when it's too early to say.</param>
/// <param name="Problems">One line per file that was left as it was, and why.</param>
public sealed record EncryptionProgress(
    EncryptionWork Work, bool Running, int DoneFiles, int Files, long DoneBytes, long Bytes, int? SecondsLeft, IReadOnlyList<string> Problems);
