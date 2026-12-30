using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace Amiki.Modules.Amy;

/// <summary>Amiki in a browser. Only the owner may use Amy, and only after she has handed this browser her code.</summary>
public sealed class BrowserConnection(IJSRuntime js, NavigationManager nav, ModuleVisibility modules) : IAmyConnection
{
    // Under "amiki.cache", which is wiped when you sign out or your session ends: whoever signs in
    // next in this browser doesn't inherit Amy.
    private const string CodeKey = "amiki.cache.desktop-code";

    public bool Allowed => modules.IsOwnersOwn;

    public bool InAmysWindow => false;

    // Amy opens amy#code=...; keep the code (only for the owner) and take it out of the address bar.
    public async ValueTask PrepareAsync()
    {
        const string mark = "#code=";
        var at = nav.Uri.IndexOf(mark, StringComparison.Ordinal);
        if (at < 0) return;
        if (Allowed) await js.InvokeVoidAsync("localStorage.setItem", CodeKey, nav.Uri[(at + mark.Length)..]);
        nav.NavigateTo("amy", replace: true);
    }

    public ValueTask<string?> CodeAsync() => js.InvokeAsync<string?>("localStorage.getItem", CodeKey);
}
