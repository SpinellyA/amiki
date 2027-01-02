using Amiki.Components;

namespace Amiki.Modules.Amy;

/// <summary>Amy's pages. The secret folder is the first thing she does; each new one gets its own page here.</summary>
public static class AmyViews
{
    public static readonly IReadOnlyList<ViewSwitch.View> All =
    [
        new("Amy", "amy"),
        new("Secret folder", "amy/secret"),
        new("Downloads", "amy/downloads"),
        new("Activity", "amy/activity"),
    ];
}
