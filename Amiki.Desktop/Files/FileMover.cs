using Amiki.Contracts.Desktop;

namespace Amiki.Desktop.Files;

/// <summary>
/// Moves files from Downloads into the secret folder and can put the last batch back. Never
/// replaces a file: when the name is taken, the newcomer becomes "photo (2).jpg".
/// </summary>
public sealed class FileMover
{
    private readonly Lock _lock = new();
    private List<(string From, string To)> _last = [];

    /// <param name="paths">Listed paths of files in <paramref name="downloads"/>.</param>
    public MoveFilesResult Move(IReadOnlyList<string> paths, string downloads, string folder)
    {
        lock (_lock)
        {
            var done = new List<(string From, string To)>();
            var problems = new List<string>();
            foreach (var path in paths.Distinct(StringComparer.OrdinalIgnoreCase))
            {
                if (FileBrowser.Find(downloads, path) is not FileInfo file) problems.Add($"{path.Split('/')[^1]} isn't in Downloads any more.");
                else if (TryMove(file.FullName, Path.Combine(folder, file.Name), problems) is { } to) done.Add((file.FullName, to));
            }
            if (done.Count > 0) _last = done;
            return new(done.Count, problems);
        }
    }

    /// <summary>Puts the last batch back in Downloads. Only until Amy restarts.</summary>
    public MoveFilesResult Undo()
    {
        lock (_lock)
        {
            var problems = new List<string>();
            var stuck = _last.Where(m => TryMove(m.To, m.From, problems) is null).ToList();
            var back = _last.Count - stuck.Count;
            _last = stuck;
            return new(back, problems);
        }
    }

    /// <summary>Where the file ended up, or null (with a problem added) when it stayed put.</summary>
    private static string? TryMove(string from, string to, List<string> problems)
    {
        try
        {
            to = FreeName(to);
            File.Move(from, to, overwrite: false);
            return to;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            problems.Add($"{Path.GetFileName(from)} couldn't be moved. Is it open somewhere?");
            return null;
        }
    }

    private static string FreeName(string path)
    {
        var (folder, name, extension) = (Path.GetDirectoryName(path)!, Path.GetFileNameWithoutExtension(path), Path.GetExtension(path));
        for (var n = 2; Path.Exists(path); n++) path = Path.Combine(folder, $"{name} ({n}){extension}");
        return path;
    }
}
