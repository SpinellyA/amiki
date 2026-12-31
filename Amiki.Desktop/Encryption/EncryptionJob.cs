using System.Diagnostics;
using Amiki.Contracts.Desktop;
using Amiki.Desktop.Files;
using Amiki.Desktop.Tags;

namespace Amiki.Desktop.Encryption;

/// <summary>
/// Encrypts (or decrypts) everything in the secret folder, one file at a time in the background.
/// Stopping it, or the PC losing power, is fine at any moment: every file is always whole in at
/// least one form, and starting again carries on with what's left.
/// </summary>
public sealed class EncryptionJob(Vault vault, SecretFolder secret, FolderTags tags)
{
    private const int MaxProblems = 50;

    private readonly Lock _lock = new();
    private readonly List<string> _problems = [];
    private readonly Stopwatch _clock = new();
    private CancellationTokenSource _stop = new();
    private Task _run = Task.CompletedTask;
    private EncryptionWork _work;
    private bool _any;
    private int _doneFiles, _files;
    private long _doneBytes, _bytes;

    public bool Running => !_run.IsCompleted;

    /// <summary>The run going on now or the last one, or null when there hasn't been one.</summary>
    public EncryptionProgress? Progress
    {
        get
        {
            lock (_lock)
            {
                if (!_any) return null;
                var left = _doneBytes > 0 && _clock.Elapsed.TotalSeconds > 3
                    ? (int?)(_clock.Elapsed.TotalSeconds * (_bytes - _doneBytes) / _doneBytes) : null;
                return new(_work, Running, _doneFiles, _files, Math.Min(_doneBytes, _bytes), _bytes, left, [.. _problems]);
            }
        }
    }

    /// <summary>Returns why not, or null when it's started.</summary>
    /// <param name="expected">How many files the person said yes to.</param>
    public string? Start(EncryptionWork work, int expected)
    {
        lock (_lock)
        {
            if (Running) return "Amy is already working on it.";
            if (!vault.TryGet(out var open, out var problem)) return problem;

            var plain = work == EncryptionWork.Encrypt ? SecretFolder.Files(open.Folder).ToList() : [];
            var locked = work == EncryptionWork.Decrypt ? open.Files : [];
            var count = plain.Count + locked.Count;
            if (count != expected) return $"The folder has {count} files for this now, not {expected}. Check it and try again.";

            (_work, _any, _doneFiles, _files, _doneBytes, _bytes) = (work, true, 0, count, 0, plain.Sum(f => f.Length) + locked.Sum(f => f.Bytes));
            _problems.Clear();
            _clock.Restart();
            _stop = new();
            var ct = _stop.Token;
            _run = Task.Run(() => work == EncryptionWork.Encrypt ? EncryptAsync(open, plain, ct) : DecryptAsync(open, locked, ct));
            return null;
        }
    }

    /// <summary>Stops after dropping the file it's halfway through, whose original is untouched.</summary>
    public async Task PauseAsync()
    {
        await _stop.CancelAsync();
        await _run;
    }

    private async Task EncryptAsync(OpenVault open, IReadOnlyList<FileInfo> files, CancellationToken ct)
    {
        try { await open.RemoveUnfinishedAsync(); }
        catch (Exception ex) when (IsAboutFiles(ex)) { /* only leftovers; the next run tries again */ }

        foreach (var file in files)
        {
            var path = Path.GetRelativePath(open.Folder, file.FullName).Replace('\\', '/');
            if (!await TryAsync(path, file.Length, () => open.AddAsync(file, path, resume: true, Count, ct))) return;
            RemoveEmpty(file.DirectoryName!, open.Folder);
        }
    }

    private async Task DecryptAsync(OpenVault open, IReadOnlyList<LockedFileInfo> files, CancellationToken ct)
    {
        var renamed = new Dictionary<string, string>();
        var finished = true;
        foreach (var file in files)
        {
            finished = await TryAsync(file.Path, file.Bytes, async () =>
            {
                var plain = await open.TakeOutAsync(file.Path, Path.Combine(open.Folder, file.Path.Replace('/', '\\')), Count, ct);
                var path = Path.GetRelativePath(open.Folder, plain).Replace('\\', '/');
                if (path != file.Path) renamed[file.Path] = path; // something else already had its name
            });
            if (!finished) break;
        }
        await tags.RenameAsync(renamed);
        if (finished) await vault.TurnOffAsync();
    }

    /// <summary>One file. A problem with it is noted and the run goes on; false means the run has to stop.</summary>
    private async Task<bool> TryAsync(string path, long bytes, Func<Task> work)
    {
        // Checked again for every file: the marker still there, the drive still plugged in.
        if (!secret.TryGet(out _, out var problem)) return Stop(problem);
        var before = Interlocked.Read(ref _doneBytes);
        try
        {
            await work();
            Interlocked.Increment(ref _doneFiles);
            return true;
        }
        catch (OperationCanceledException) { return false; }
        catch (ObjectDisposedException) { return Stop("The secret folder was locked."); }
        catch (NoRoomException ex) { return Stop(ex.Message); }
        catch (Exception ex) when (IsAboutFiles(ex))
        {
            Interlocked.Exchange(ref _doneBytes, before + bytes); // skipped, so it doesn't count as still to do
            Note(ex is InvalidDataException ? $"{path}: {ex.Message}" : $"{path} was left as it was. Is it open somewhere?");
            return true;
        }
    }

    private bool Stop(string problem)
    {
        Note(problem);
        return false;
    }

    private void Note(string problem)
    {
        lock (_lock)
            if (_problems.Count < MaxProblems) _problems.Add(problem);
    }

    private void Count(long bytes) => Interlocked.Add(ref _doneBytes, bytes);

    private static bool IsAboutFiles(Exception ex) => ex is IOException or UnauthorizedAccessException or InvalidDataException;

    // Folder names would give things away, so folders that are now empty go too. Never the secret folder itself.
    private static void RemoveEmpty(string folder, string top)
    {
        try
        {
            while (folder.Length > top.Length && !Directory.EnumerateFileSystemEntries(folder).Any())
            {
                Directory.Delete(folder);
                folder = Path.GetDirectoryName(folder)!;
            }
        }
        catch (Exception ex) when (IsAboutFiles(ex)) { /* an empty folder left behind does no harm */ }
    }
}
