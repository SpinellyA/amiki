using Amiki.Domain.People;

namespace Amiki.Contracts.People;

/// <summary>The modules you want hidden, by address ("wishlist"). Replaces the whole list; empty shows everything.</summary>
public sealed record HiddenModulesRequest(IReadOnlyList<string> Modules)
{
    public string? Validate() =>
        Modules is null || Modules.Any(m => m is null) ? "Say which modules to hide."
        : Modules.Count > AppUser.MaxHiddenModules || Modules.Any(m => m.Length > AppUser.MaxModuleName) ? "That's not a list of modules."
        : null;
}
