namespace Amiki.Contracts;

/// <summary>
/// Who's signed in, as returned by GET /auth/me. SignInEnabled is false in local dev without Google.
/// IsOwner: the person who runs this Amiki (can add people, and view the accounts the server allows).
/// NoticePending: someone new who hasn't read what the owner can and can't see yet.
/// OwnerCanView: whether the owner may look at this person's data (never their diary).
/// HiddenModules: the modules they chose not to see, by address ("wishlist").
/// </summary>
public sealed record SessionInfo(
    string Email,
    string Name,
    bool SignInEnabled,
    bool IsOwner = true,
    bool NoticePending = false,
    bool OwnerCanView = false,
    IReadOnlyList<string>? HiddenModules = null);
