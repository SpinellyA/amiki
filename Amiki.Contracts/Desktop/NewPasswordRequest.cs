namespace Amiki.Contracts.Desktop;

/// <param name="Proof">The current password, or the recovery key when that's forgotten.</param>
public sealed record NewPasswordRequest(string Proof, string NewPassword);
