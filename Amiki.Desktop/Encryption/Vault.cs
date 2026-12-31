using System.Diagnostics.CodeAnalysis;
using Amiki.Contracts.Desktop;
using Amiki.Desktop.Files;
using Amiki.Desktop.Tags;
using Amiki.Desktop.Thumbnails;

namespace Amiki.Desktop.Encryption;

/// <summary>
/// Whether the secret folder is encrypted, and holding the key while it's unlocked. The password is
/// never kept; locking wipes the key.
/// </summary>
public sealed class Vault(
    SecretFolder secret, KeyFiles keys, IThumbnailMaker thumbnails, ViewTickets tickets, TemporaryCopies copies, TimeProvider time)
{
    private readonly SemaphoreSlim _turn = new(1);
    private volatile OpenVault? _open;
    private long _lastUsed;

    /// <summary>How long it has been unlocked without being used, or null when it's locked.</summary>
    public TimeSpan? Idle => _open is null ? null : time.GetElapsedTime(Interlocked.Read(ref _lastUsed));

    public void Touch() => Interlocked.Exchange(ref _lastUsed, time.GetTimestamp());

    public EncryptionState StateOf(string folder) =>
        IsOpen(folder, out _) ? EncryptionState.Unlocked
        : KeyFiles.IsIn(folder) || OpenVault.LockedFiles(folder).Any() ? EncryptionState.Locked
        : EncryptionState.Off;

    /// <summary>The unlocked folder, or why it can't be used.</summary>
    public bool TryGet([NotNullWhen(true)] out OpenVault? open, [NotNullWhen(false)] out string? problem)
    {
        open = null;
        if (!secret.TryGet(out var folder, out problem)) return false;
        if (IsOpen(folder, out open)) return true;
        problem = "The secret folder is locked.";
        return false;
    }

    /// <summary>
    /// Works on the folder while nobody can lock it or turn encryption on or off. The work gets the
    /// folder and, when it's encrypted, the unlocked vault. Returns what the work said, or why it
    /// can't be done now.
    /// </summary>
    public Task<string?> WithFolderAsync(Func<string, OpenVault?, Task<string?>> work) => InTurnAsync(async () =>
    {
        if (!secret.TryGet(out var folder, out var problem)) return problem;
        if (StateOf(folder) == EncryptionState.Off) return await work(folder, null);
        if (!TryGet(out var open, out problem)) return problem;
        Touch();
        return await work(folder, open);
    });

    public SecretFolderStatus Status()
    {
        if (!secret.TryGet(out var folder, out var problem)) return new(folder, folder is null ? null : problem, 0, 0);
        var plain = SecretFolder.Files(folder).ToList();
        var (count, bytes) = (plain.Count, plain.Sum(f => f.Length));
        if (IsOpen(folder, out var open))
            return new(folder, null, open.Files.Count, open.Files.Sum(f => f.Bytes), new(EncryptionState.Unlocked, count, bytes, open.Damaged));
        if (StateOf(folder) == EncryptionState.Off) return new(folder, null, count, bytes, new(EncryptionState.Off));
        var locked = OpenVault.LockedFiles(folder).ToList();
        return new(folder, null, locked.Count, locked.Sum(f => new FileInfo(f).Length), new(EncryptionState.Locked, count, bytes));
    }

    /// <summary>Turns encryption on. Nothing is encrypted yet; this only makes the key.</summary>
    public Task<(string? RecoveryKey, string? Problem)> TurnOnAsync(string password) => InTurnAsync<(string?, string?)>(async () =>
    {
        if (PasswordRules.Problem(password) is { } weak) return (null, weak);
        if (!secret.TryGet(out var folder, out var problem)) return (null, problem);
        if (StateOf(folder) != EncryptionState.Off) return (null, "This folder is already encrypted.");
        var key = VaultKey.New();
        keys.Write(folder, secret.Id, KeyFile.Wrap(key, password));
        await OpenAsync(folder, key);
        return (RecoveryKey.Write(key), null);
    });

    /// <summary>Returns why not, or null when it's unlocked.</summary>
    public Task<string?> UnlockAsync(string password) => InTurnAsync(async () =>
    {
        if (!secret.TryGet(out var folder, out var problem)) return problem;
        if (keys.Read(folder, secret.Id) is not { } file) return "The key file is gone. Use your recovery key instead.";
        if (file.Unwrap(password) is not { } key) return "That isn't the password.";
        await OpenAsync(folder, key);
        return null;
    });

    /// <summary>Sets a new password, given the current one or the recovery key. Also unlocks.</summary>
    public Task<string?> ChangePasswordAsync(string proof, string newPassword) => InTurnAsync(async () =>
    {
        if (PasswordRules.Problem(newPassword) is { } weak) return weak;
        if (!secret.TryGet(out var folder, out var problem)) return problem;
        if (StateOf(folder) == EncryptionState.Off) return "This folder isn't encrypted.";
        var file = keys.Read(folder, secret.Id);
        var key = RecoveryKey.Read(proof) is { } recovered && Opens(recovered, file, folder) ? recovered : file?.Unwrap(proof);
        if (key is null) return "That's neither the password nor the recovery key.";
        keys.Write(folder, secret.Id, KeyFile.Wrap(key, newPassword));
        await OpenAsync(folder, key);
        return null;
    });

    /// <summary>The recovery key again. Asks for the password even while unlocked.</summary>
    public (string? RecoveryKey, string? Problem) ShowRecoveryKey(string password)
    {
        if (!secret.TryGet(out var folder, out var problem)) return (null, problem);
        using var key = keys.Read(folder, secret.Id)?.Unwrap(password);
        return key is null ? (null, "That isn't the password.") : (RecoveryKey.Write(key), null);
    }

    public Task LockAsync() => InTurnAsync(async () =>
    {
        await CloseAsync();
        return true;
    });

    /// <summary>Back to an ordinary folder, but only once nothing encrypted is left in it.</summary>
    public Task<bool> TurnOffAsync() => InTurnAsync(async () =>
    {
        if (!TryGet(out var open, out _) || OpenVault.LockedFiles(open.Folder).Any()) return false;
        if (!await TryTagsAsync(() => TagBookFile.UnsealAsync(open))) return false;
        await CloseAsync();
        KeyFiles.RemoveFrom(open.Folder);
        var locked = OpenVault.LockedFolder(open.Folder);
        if (Directory.Exists(locked) && !Directory.EnumerateFileSystemEntries(locked).Any()) Directory.Delete(locked);
        return true;
    });

    private bool IsOpen(string folder, [NotNullWhen(true)] out OpenVault? open)
    {
        open = _open;
        if (open?.Folder != folder) open = null;
        return open is not null;
    }

    private async Task OpenAsync(string folder, VaultKey key)
    {
        var open = new OpenVault(folder, key, thumbnails);
        await TryTagsAsync(() => TagBookFile.SealAsync(open));
        await CloseAsync();
        Touch();
        _open = open;
    }

    private async Task CloseAsync()
    {
        var open = _open;
        _open = null;
        tickets.Clear();
        copies.Clear();
        if (open is not null) await open.CloseAsync();
    }

    /// <summary>False when Windows got in the way. Damaged tags are left as they are; they don't hold up the files.</summary>
    private static async Task<bool> TryTagsAsync(Func<Task> work)
    {
        try { await work(); }
        catch (InvalidDataException) { return true; }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { return false; }
        return true;
    }

    // Without a key file, any encrypted file can tell whether the key is the right one.
    private static bool Opens(VaultKey key, KeyFile? file, string folder)
    {
        if (file is not null) return file.IsFor(key);
        return OpenVault.LockedFiles(folder).Any(path =>
        {
            try { using var stream = new LockedFileStream(path, key); return true; }
            catch (Exception ex) when (ex is IOException or InvalidDataException) { return false; }
        });
    }

    private async Task<T> InTurnAsync<T>(Func<Task<T>> work)
    {
        await _turn.WaitAsync();
        try { return await Task.Run(work); }
        finally { _turn.Release(); }
    }
}
