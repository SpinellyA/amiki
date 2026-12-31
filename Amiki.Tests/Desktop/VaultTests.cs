using Amiki.Contracts.Desktop;
using Amiki.Desktop.Encryption;
using Amiki.Desktop.Files;
using Amiki.Desktop.Settings;
using Amiki.Desktop.Tags;

namespace Amiki.Tests.Desktop;

/// <summary>Encrypting a real, throwaway folder on disk.</summary>
public sealed class VaultTests : IDisposable
{
    private const string Password = "correct horse";

    private readonly string _root = Path.Combine(Path.GetTempPath(), $"amiki-vault-{Guid.NewGuid():N}");
    private readonly DesktopSettingsFile _settings;
    private readonly SecretFolder _secret;
    private readonly TemporaryCopies _copies;
    private readonly ViewTickets _tickets = new();
    private readonly Vault _vault;
    private readonly EncryptionJob _job;

    private string Top => Path.Combine(_root, "Vault");
    private string Locked => OpenVault.LockedFolder(Top);

    public VaultTests()
    {
        Directory.CreateDirectory(_root);
        _settings = new DesktopSettingsFile(Path.Combine(_root, "settings", "settings.json"));
        _secret = new SecretFolder(new FolderRules(new ProtectedPlaces([], [])), _settings);
        _copies = new TemporaryCopies(_settings);
        Assert.Null(_secret.Choose(Top));
        (_vault, _job) = NewAmy();
    }

    public void Dispose() => Directory.Delete(_root, recursive: true);

    [Fact]
    public async Task Everything_is_encrypted_and_comes_back_exactly_as_it_was()
    {
        var changed = new DateTime(2024, 5, 6, 7, 8, 9, DateTimeKind.Utc);
        Put("notes.txt", "hello");
        Put("Trip/Day 1/beach.jpg", "sand");
        Put("empty.txt", "");
        File.SetLastWriteTimeUtc(At("Trip/Day 1/beach.jpg"), changed);
        File.SetAttributes(At("notes.txt"), FileAttributes.ReadOnly);

        await TurnOnAsync();
        await RunAsync(EncryptionWork.Encrypt, 3);

        Assert.Equal("Locked files", Path.GetFileName(Assert.Single(Directory.GetDirectories(Top))));
        Assert.Equal([".amy", ".amy-key"], Directory.GetFiles(Top).Select(Path.GetFileName).Order());
        Assert.Equal(3, Directory.GetFiles(Locked).Length);
        Assert.Equal("sand", Text("Trip/Day 1/beach.jpg"));

        await RunAsync(EncryptionWork.Decrypt, 3);

        Assert.Equal("hello", File.ReadAllText(At("notes.txt")));
        Assert.Equal("", File.ReadAllText(At("empty.txt")));
        Assert.Equal("sand", File.ReadAllText(At("Trip/Day 1/beach.jpg")));
        Assert.Equal(changed, File.GetLastWriteTimeUtc(At("Trip/Day 1/beach.jpg")));
        Assert.Equal(EncryptionState.Off, _vault.StateOf(Top));
        Assert.False(Directory.Exists(Locked));
    }

    [Fact]
    public async Task Locking_forgets_everything_until_the_password()
    {
        Put("a.txt", "a");
        await TurnOnAsync();
        await RunAsync(EncryptionWork.Encrypt, 1);
        var ticket = _tickets.For("a.txt");

        await _vault.LockAsync();

        Assert.False(_vault.TryGet(out _, out _));
        Assert.Null(_tickets.PathOf(ticket));
        Assert.Equal((1, EncryptionState.Locked), (_vault.Status().Files, _vault.Status().Encryption!.State));
        Assert.NotNull(await _vault.UnlockAsync("wrong password"));
        Assert.Null(await _vault.UnlockAsync(Password));
        Assert.Equal("a", Text("a.txt"));
    }

    [Fact]
    public async Task A_forgotten_password_can_be_replaced_with_the_recovery_key()
    {
        const string next = "brand new password";
        Put("a.txt", "a");
        var recovery = await TurnOnAsync();
        await RunAsync(EncryptionWork.Encrypt, 1);
        await _vault.LockAsync();

        Assert.NotNull(await _vault.ChangePasswordAsync("no idea", next));
        Assert.NotNull(await _vault.ChangePasswordAsync(RecoveryKey.Write(VaultKey.New()), next));
        Assert.Null(await _vault.ChangePasswordAsync(recovery, next));

        await _vault.LockAsync();
        Assert.NotNull(await _vault.UnlockAsync(Password));
        Assert.Null(await _vault.UnlockAsync(next));
        Assert.Equal("a", Text("a.txt"));
        Assert.Equal(recovery, _vault.ShowRecoveryKey(next).RecoveryKey);
    }

    [Fact]
    public async Task Losing_the_key_file_isnt_the_end()
    {
        Put("a.txt", "a");
        var recovery = await TurnOnAsync();
        await RunAsync(EncryptionWork.Encrypt, 1);
        await _vault.LockAsync();

        File.Delete(At(KeyFiles.Name)); // the spare next to the settings still works
        Assert.Null(await _vault.UnlockAsync(Password));
        await _vault.LockAsync();

        Directory.Delete(Path.Combine(_settings.Folder, "keys"), recursive: true);
        Assert.Equal(EncryptionState.Locked, _vault.StateOf(Top));
        Assert.NotNull(await _vault.UnlockAsync(Password));
        Assert.NotNull(await _vault.ChangePasswordAsync(RecoveryKey.Write(VaultKey.New()), Password));
        Assert.Null(await _vault.ChangePasswordAsync(recovery, Password));
        Assert.Equal("a", Text("a.txt"));
    }

    [Fact]
    public async Task A_run_that_was_cut_off_is_finished_without_doubles()
    {
        Put("a.txt", "aaa");
        Put("b.txt", "bbb");
        await TurnOnAsync();
        await RunAsync(EncryptionWork.Encrypt, 2);

        // As if the power went: a's original was about to be removed, and c was half written.
        Put("a.txt", "aaa");
        Put("c.txt", "ccc");
        File.WriteAllText(Path.Combine(Locked, $"{Guid.NewGuid():N}.amylock.partial"), "half");
        var (vault, job) = NewAmy();
        Assert.Null(await vault.UnlockAsync(Password));
        Assert.Null(job.Start(EncryptionWork.Encrypt, 2));
        await WaitAsync(job);

        Assert.True(vault.TryGet(out var open, out _));
        Assert.Equal(["a.txt", "b.txt", "c.txt"], open.Files.Select(f => f.Path).Order());
        Assert.Equal(3, Directory.GetFiles(Locked).Length);
        Assert.Empty(SecretFolder.Files(Top));
    }

    [Fact]
    public async Task A_different_file_with_the_same_name_is_kept_too()
    {
        Put("a.txt", "old");
        await TurnOnAsync();
        await RunAsync(EncryptionWork.Encrypt, 1);
        Put("a.txt", "new");
        await RunAsync(EncryptionWork.Encrypt, 1);

        Assert.Equal("old", Text("a.txt"));
        Assert.Equal("new", Text("a (2).txt"));
    }

    [Fact]
    public async Task A_file_thats_in_use_is_left_alone_and_reported()
    {
        Put("busy.txt", "busy");
        Put("free.txt", "free");
        await TurnOnAsync();
        using (File.Open(At("busy.txt"), FileMode.Open, FileAccess.ReadWrite, FileShare.None)) await RunAsync(EncryptionWork.Encrypt, 2);

        Assert.Equal("busy", File.ReadAllText(At("busy.txt")));
        Assert.StartsWith("busy.txt", Assert.Single(_job.Progress!.Problems));
        Assert.Single(Directory.GetFiles(Locked));
    }

    [Fact]
    public async Task An_original_that_cant_be_removed_stays_the_only_copy()
    {
        Put("held.txt", "held");
        await TurnOnAsync();
        // Another program is reading it: Windows doesn't let Amy take it away from under that program.
        using (File.Open(At("held.txt"), FileMode.Open, FileAccess.Read, FileShare.Read)) await RunAsync(EncryptionWork.Encrypt, 1);

        Assert.Equal("held", File.ReadAllText(At("held.txt")));
        Assert.Empty(EncryptedOnDisk());
        Assert.Single(_job.Progress!.Problems);
    }

    [Fact]
    public async Task Nothing_starts_when_the_folder_holds_more_than_you_agreed_to()
    {
        Put("a.txt", "a");
        Put("b.txt", "b");
        await TurnOnAsync();

        Assert.NotNull(_job.Start(EncryptionWork.Encrypt, 1));
        Assert.Equal(2, SecretFolder.Files(Top).Count());
    }

    [Fact]
    public async Task Without_its_marker_nothing_is_encrypted()
    {
        Put("a.txt", "a");
        await TurnOnAsync();
        File.Delete(At(SecretFolder.MarkerName));

        Assert.NotNull(_job.Start(EncryptionWork.Encrypt, 1));
        Assert.Equal("a", File.ReadAllText(At("a.txt")));
    }

    [Fact]
    public async Task Pausing_halfway_loses_nothing()
    {
        var big = new byte[60 * 1024 * 1024];
        Random.Shared.NextBytes(big);
        File.WriteAllBytes(At("big.bin"), big);
        await TurnOnAsync();

        Assert.Null(_job.Start(EncryptionWork.Encrypt, 1));
        while (_job.Progress!.DoneBytes == 0) await Task.Delay(1);
        await _job.PauseAsync();

        Assert.True(File.ReadAllBytes(At("big.bin")).AsSpan().SequenceEqual(big));
        Assert.Empty(EncryptedOnDisk());
        await RunAsync(EncryptionWork.Encrypt, 1);
        Assert.False(File.Exists(At("big.bin")));
    }

    [Fact]
    public async Task A_damaged_file_is_counted_and_keeps_encryption_on()
    {
        Put("a.txt", "a");
        Put("b.txt", "b");
        await TurnOnAsync();
        await RunAsync(EncryptionWork.Encrypt, 2);
        await _vault.LockAsync();
        var file = Directory.GetFiles(Locked)[0];
        var bytes = File.ReadAllBytes(file);
        bytes[60] ^= 1;
        File.WriteAllBytes(file, bytes);

        Assert.Null(await _vault.UnlockAsync(Password));
        Assert.Equal((1, 1), (_vault.Status().Files, _vault.Status().Encryption!.Damaged));

        await RunAsync(EncryptionWork.Decrypt, 1);
        Assert.True(File.Exists(file));
        Assert.True(File.Exists(At(KeyFiles.Name)));
    }

    [Fact]
    public async Task Your_own_folder_called_Locked_files_is_encrypted_too()
    {
        Put("Locked files/mine.txt", "mine");
        await TurnOnAsync();
        await RunAsync(EncryptionWork.Encrypt, 1);

        Assert.Equal("mine", Text("Locked files/mine.txt"));
        Assert.Single(Directory.GetFiles(Locked));
    }

    [Fact]
    public async Task Weak_passwords_and_a_second_key_are_refused()
    {
        Assert.NotNull((await _vault.TurnOnAsync("short")).Problem);
        await TurnOnAsync();
        Assert.NotNull((await _vault.TurnOnAsync(Password)).Problem);
    }

    [Fact]
    public async Task Tags_are_encrypted_with_the_folder_and_readable_again_after()
    {
        var tags = new FolderTags(_vault);
        Put("a.txt", "a");
        Assert.Null(await tags.ChangeAsync(book => book.Add("a.txt", "secret_tag")));
        Assert.Contains("secret_tag", File.ReadAllText(At(TagBookFile.Name)));

        await TurnOnAsync();
        Assert.DoesNotContain("secret_tag", File.ReadAllText(At(TagBookFile.Name)));
        await RunAsync(EncryptionWork.Encrypt, 1);
        Assert.Null(await tags.ChangeAsync(book => book.Add("a.txt", "another")));
        Assert.DoesNotContain("another", File.ReadAllText(At(TagBookFile.Name)));

        await _vault.LockAsync();
        Assert.Null((await tags.ReadAsync()).Book);
        Assert.NotNull(await tags.ChangeAsync(_ => null));
        Assert.Null(await _vault.UnlockAsync(Password));

        // Another a.txt is in the way, so the tagged one comes out as "a (2).txt", tags and all.
        Put("a.txt", "in the way");
        await RunAsync(EncryptionWork.Decrypt, 1);
        Assert.Equal(EncryptionState.Off, _vault.StateOf(Top));
        Assert.Equal(["another", "secret_tag"], (await tags.ReadAsync()).Book!.Of("a (2).txt").Tags);
        Assert.Contains("secret_tag", File.ReadAllText(At(TagBookFile.Name)));
    }

    [Fact]
    public async Task Damaged_tags_are_never_started_over_and_dont_block_the_files()
    {
        var tags = new FolderTags(_vault);
        Put("a.txt", "a");
        await TurnOnAsync();
        await RunAsync(EncryptionWork.Encrypt, 1);
        Assert.Null(await tags.ChangeAsync(book => book.Add("a.txt", "x")));
        await _vault.LockAsync();
        var damaged = File.ReadAllBytes(At(TagBookFile.Name));
        damaged[^1] ^= 1;
        File.SetAttributes(At(TagBookFile.Name), FileAttributes.Normal);
        File.WriteAllBytes(At(TagBookFile.Name), damaged);

        Assert.Null(await _vault.UnlockAsync(Password));
        Assert.Contains(TagBookFile.Name, await tags.ChangeAsync(book => book.Add("a.txt", "y")));
        Assert.Equal(damaged, File.ReadAllBytes(At(TagBookFile.Name)));
        await RunAsync(EncryptionWork.Decrypt, 1);
        Assert.Equal("a", File.ReadAllText(At("a.txt")));
    }

    [Fact]
    public async Task It_locks_by_itself_after_a_while()
    {
        var clock = new ManualClock();
        var (vault, job) = NewAmy(clock);
        using var autoLock = new AutoLock(vault, job, _copies);
        Assert.Null((await vault.TurnOnAsync(Password)).Problem);

        clock.Advance(AutoLock.After - TimeSpan.FromMinutes(1));
        await autoLock.CheckAsync();
        Assert.NotNull(vault.Idle);

        clock.Advance(TimeSpan.FromMinutes(2));
        await autoLock.CheckAsync();
        Assert.Null(vault.Idle);
    }

    private (Vault, EncryptionJob) NewAmy(TimeProvider? time = null)
    {
        var vault = new Vault(_secret, new KeyFiles(_settings), new FakeThumbnails(), _tickets, _copies, time ?? TimeProvider.System);
        return (vault, new EncryptionJob(vault, _secret, new FolderTags(vault)));
    }

    private async Task<string> TurnOnAsync()
    {
        var (recovery, problem) = await _vault.TurnOnAsync(Password);
        Assert.Null(problem);
        return recovery!;
    }

    private async Task RunAsync(EncryptionWork work, int files)
    {
        Assert.Null(_job.Start(work, files));
        await WaitAsync(_job);
    }

    private static async Task WaitAsync(EncryptionJob job)
    {
        for (var i = 0; job.Running && i < 6000; i++) await Task.Delay(5);
        Assert.False(job.Running);
    }

    private string[] EncryptedOnDisk() => Directory.Exists(Locked) ? Directory.GetFiles(Locked) : [];

    private string At(string path) => Path.Combine(Top, path.Replace('/', '\\'));

    private void Put(string path, string text)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(At(path))!);
        File.WriteAllText(At(path), text);
    }

    private string Text(string path)
    {
        Assert.True(_vault.TryGet(out var open, out _));
        using var reader = new StreamReader(open.Read(path)!);
        return reader.ReadToEnd();
    }
}
