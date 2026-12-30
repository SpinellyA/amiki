using Amiki.Data;

namespace Amiki.Modules;

/// <summary>
/// Which modules you see in the menu and on the dashboard. Hiding one only changes the view: its
/// data stays, and its page still opens from a link. The choice is saved with your account, so
/// it's the same on every device.
/// </summary>
public sealed class ModuleVisibility(IEnumerable<ModuleInfo> modules, Session session, Viewing viewing, PeopleClient people)
{
    private readonly List<ModuleInfo> _modules = [.. modules.OrderBy(m => m.Order)];

    /// <summary>Every module there is for you, hidden or not.</summary>
    public IReadOnlyList<ModuleInfo> All => [.. _modules.Where(m => !m.OwnerOnly || IsOwnersOwn)];

    /// <summary>The owner, looking at their own Amiki.</summary>
    public bool IsOwnersOwn => session.Current is { IsOwner: true } && !viewing.IsViewing;

    public IEnumerable<ModuleInfo> Visible => All.Where(m => IsVisible(m.Href));

    /// <summary>Looking at someone else's Amiki shows everything: what you hid is about yours.</summary>
    public bool IsVisible(string href) => viewing.IsViewing || !Hidden.Contains(href);

    public bool AnyHidden => All.Any(m => !IsVisible(m.Href));

    /// <summary>Shows or hides one module. Null when it's saved, or the reason it wasn't.</summary>
    public Task<string?> SetAsync(ModuleInfo module, bool visible) =>
        SaveAsync(visible ? [.. Hidden.Where(h => h != module.Href)] : [.. Hidden.Append(module.Href).Distinct()]);

    public Task<string?> ShowAllAsync() => SaveAsync([]);

    private IReadOnlyList<string> Hidden => session.Current?.HiddenModules ?? [];

    // Changes on screen right away, and goes back if the server didn't save it.
    private async Task<string?> SaveAsync(IReadOnlyList<string> hidden)
    {
        var before = Hidden;
        session.ModulesHidden(hidden);
        var problem = await people.HideModulesAsync(hidden);
        if (problem is not null) session.ModulesHidden(before);
        return problem;
    }
}
