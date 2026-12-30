namespace Amiki.Contracts.Desktop;

public static class PasswordRules
{
    public const int MinLength = 10;

    /// <summary>Why this can't be the secret folder's password, or null when it can.</summary>
    public static string? Problem(string? password) =>
        string.IsNullOrWhiteSpace(password) || password.Length < MinLength ? $"Use at least {MinLength} characters. A few random words work well." : null;
}
