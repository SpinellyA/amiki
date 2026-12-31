using Amiki.Contracts.Desktop;

namespace Amiki.Modules.Amy;

/// <summary>Which style in app.css colors something.</summary>
public static class TagColors
{
    public static string Class(TagColor color) => $"tag-{color.ToString().ToLowerInvariant()}";

    public static string ClassOf(string category, TagLibrary library) =>
        Class(library.Categories.FirstOrDefault(c => c.Name == category)?.Color ?? TagColor.Grey);
}
