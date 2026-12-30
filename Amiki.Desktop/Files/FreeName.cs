namespace Amiki.Desktop.Files;

/// <summary>Finds a name nobody has yet: "photo.jpg", then "photo (2).jpg". Nothing is ever replaced.</summary>
public static class FreeName
{
    public static string For(string path, Func<string, bool> taken)
    {
        var extension = Path.GetExtension(path);
        var name = path[..^extension.Length];
        for (var n = 2; taken(path); n++) path = $"{name} ({n}){extension}";
        return path;
    }
}
