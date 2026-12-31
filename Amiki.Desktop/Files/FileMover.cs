using Amiki.Contracts.Desktop;
using Amiki.Desktop.Encryption;
using Amiki.Desktop.Tags;

namespace Amiki.Desktop.Files;

/// <summary>
/// Moves files between Downloads and the secret folder, encrypting or decrypting on the way when
/// that's on. Can put the last batch from Downloads back. Never replaces a file.
/// </summary>
public sealed class FileMover(DesktopOptions options, FolderTags tags)
{
    private readonly SemaphoreSlim _turn = new(1);
    private List<(string From, string Path)> _last = [];

    /// <param name="paths">Listed paths of files in Downloads.</param>
    public Task<MoveFilesResult> MoveInAsync(IReadOnlyList<string> paths, IFolderFiles secret) => InTurnAsync(async () =>
    {
        var done = new List<(string From, string Path)>();
        var problems = new List<string>();
        foreach (var path in paths.Distinct(StringComparer.OrdinalIgnoreCase))
        {
            if (FileBrowser.Find(options.Downloads, path) is not FileInfo file) problems.Add($"{NameOf(path)} isn't in Downloads any more.");
            else await TryAsync(file.Name, problems, async () => done.Add((file.FullName, await secret.AddAsync(file))));
        }
        if (done.Count > 0) _last = done;
        await tags.ForgetAsync([.. done.Select(d => d.Path)]); // whatever had this name before is gone
        return new MoveFilesResult(done.Count, problems);
    });

    /// <summary>Puts the last batch back in Downloads. Only until Amy restarts.</summary>
    public Task<MoveFilesResult> UndoAsync(IFolderFiles secret) => InTurnAsync(async () =>
    {
        var problems = new List<string>();
        var stuck = new List<(string From, string Path)>();
        foreach (var moved in _last)
            if (!await TryAsync(NameOf(moved.Path), problems, () => secret.TakeOutAsync(moved.Path, moved.From))) stuck.Add(moved);
        var back = _last.Count - stuck.Count;
        await tags.ForgetAsync([.. _last.Except(stuck).Select(m => m.Path)]);
        _last = stuck;
        return new MoveFilesResult(back, problems);
    });

    /// <param name="paths">Listed paths of files in the secret folder. They end up in Downloads as ordinary files, without their tags.</param>
    public Task<MoveFilesResult> TakeOutAsync(IReadOnlyList<string> paths, IFolderFiles secret) => InTurnAsync(async () =>
    {
        var done = new List<string>();
        var problems = new List<string>();
        foreach (var path in paths.Distinct(StringComparer.OrdinalIgnoreCase))
            if (await TryAsync(NameOf(path), problems, () => secret.TakeOutAsync(path, Path.Combine(options.Downloads, NameOf(path))))) done.Add(path);
        await tags.ForgetAsync(done);
        return new MoveFilesResult(done.Count, problems);
    });

    /// <summary>False (with a problem added) when the file stayed put.</summary>
    private static async Task<bool> TryAsync(string name, List<string> problems, Func<Task> move)
    {
        try
        {
            await move();
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidDataException or ObjectDisposedException)
        {
            problems.Add(ex switch
            {
                FileNotFoundException => $"{name} isn't there any more.",
                NoRoomException or InvalidDataException => $"{name}: {ex.Message}",
                ObjectDisposedException => $"{name} stayed: the secret folder was locked.",
                _ => $"{name} couldn't be moved. Is it open somewhere?",
            });
            return false;
        }
    }

    private static string NameOf(string path) => path[(path.LastIndexOf('/') + 1)..];

    private async Task<T> InTurnAsync<T>(Func<Task<T>> work)
    {
        await _turn.WaitAsync();
        try { return await work(); }
        finally { _turn.Release(); }
    }
}
