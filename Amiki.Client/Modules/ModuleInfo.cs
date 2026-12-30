namespace Amiki.Modules;

/// <summary>
/// What a module tells the shell about itself: a nav entry and optional dashboard widgets.
/// Each module registers one of these from its own AddXxxModule() extension, so adding a
/// module never means editing the layout or the dashboard.
/// </summary>
/// <param name="Href">Its page, and also its name when someone hides it, so don't change it lightly.</param>
/// <param name="Overlay">Optional component rendered on every page (e.g. Inbox's quick-capture button). Gone while the module is hidden.</param>
/// <param name="Background">Optional component on every page that shows nothing and keeps working even while the module is hidden.</param>
/// <param name="OwnerOnly">Only the owner sees it, and only in their own Amiki.</param>
/// <param name="Section">Which heading of the side nav it's listed under.</param>
public sealed record ModuleInfo(
    string Name,
    string Icon,
    string Href,
    int Order = 100,
    IReadOnlyList<WidgetInfo>? Widgets = null,
    Type? Overlay = null,
    Type? Background = null,
    NavSection Section = NavSection.Plan,
    bool OwnerOnly = false);

/// <param name="Span">Width on the 12-column dashboard grid at desktop size.</param>
public sealed record WidgetInfo(Type Component, int Span = 6);
