namespace Amiki.Desktop.Files;

/// <summary>
/// Which folders may be the secret one. The point is that a folder full of ordinary things
/// (a whole drive, Documents, your code) can never end up being locked by mistake.
/// </summary>
public sealed class FolderRules(ProtectedPlaces places)
{
    /// <summary>Why this path can't be used, or null when it can. Looks only at where it is, not what's in it.</summary>
    public string? Problem(string? path)
    {
        if (string.IsNullOrWhiteSpace(path)) return @"Type the folder's full path, like D:\Vault.";
        // Network shares and Windows' special \\?\ paths; those would get around the checks below.
        if (path.StartsWith(@"\\") || path.StartsWith("//")) return "Use a folder on this PC, not a network one.";
        if (!Path.IsPathFullyQualified(path)) return @"Type the full path, starting with the drive, like D:\Vault.";
        if (path.IndexOfAny(['<', '>', '"', '|', '?', '*', '\0']) >= 0 || path.IndexOf(':', 2) >= 0) return "That isn't a valid folder path.";

        var folder = Clean(path);
        if (Same(folder, Path.GetPathRoot(folder)!)) return "That's a whole drive. Pick a folder made just for this.";
        if (places.OffLimits.Select(Clean).Any(p => Within(folder, p) || Within(p, folder)))
            return "Windows, your programs, your code or cloud sync use that place. Pick somewhere else.";
        if (places.NotDirectly.Select(Clean).Any(p => Within(p, folder)))
            return "That folder holds ordinary files. Make a new folder inside it instead.";

        for (var at = new DirectoryInfo(folder); at is not null; at = at.Parent)
        {
            if (at.Exists && at.LinkTarget is not null) return "That path goes through a shortcut to another folder. Use the real one.";
            if (Path.Exists(Path.Combine(at.FullName, ".git"))) return "That's inside a code project. Pick somewhere else.";
        }
        return null;
    }

    /// <summary>One spelling per folder: full, no "..", no slash at the end (except a drive's own).</summary>
    public static string Clean(string path) => Path.TrimEndingDirectorySeparator(Path.GetFullPath(path));

    private static bool Same(string a, string b) => a.Equals(b, StringComparison.OrdinalIgnoreCase);

    private static bool Within(string folder, string parent) =>
        Same(folder, parent)
        || folder.StartsWith(Path.EndsInDirectorySeparator(parent) ? parent : parent + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase);
}
