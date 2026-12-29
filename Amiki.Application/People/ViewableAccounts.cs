using Amiki.Domain.People;

namespace Amiki.Application.People;

/// <summary>
/// Whose Amiki the owner may look at, by email. Nobody unless they're listed in the server's
/// settings (Amiki:OwnerCanView). Deliberately not something the app can change: a switch the
/// owner could flip wouldn't be a limit on the owner.
/// </summary>
public sealed class ViewableAccounts(IEnumerable<string> emails)
{
    private readonly HashSet<string> _emails =
        [.. emails.Where(e => !string.IsNullOrWhiteSpace(e)).Select(AppUser.Normalize)];

    public bool Includes(AppUser person) => !person.IsOwner && _emails.Contains(person.Email);
}
