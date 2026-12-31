using Amiki.Desktop.Encryption;

namespace Amiki.Desktop.Tags;

/// <summary>
/// The secret folder's tags. They're read from disk each time, so nothing has to be forgotten when
/// the folder locks.
/// </summary>
public sealed class FolderTags(Vault vault)
{
    /// <summary>The tags as they are now, or why they can't be read.</summary>
    public async Task<(TagBook? Book, string? Problem)> ReadAsync()
    {
        TagBook? book = null;
        var problem = await TryAsync((folder, open) =>
        {
            book = TagBookFile.Read(folder, open);
            return Task.FromResult<string?>(null);
        });
        return (book, problem);
    }

    /// <summary>Changes the tags and saves them. Returns why not, or null when it's done.</summary>
    /// <param name="change">Returns why it can't be done, and then nothing is saved.</param>
    public Task<string?> ChangeAsync(Func<TagBook, string?> change) => TryAsync(async (folder, open) =>
    {
        var book = TagBookFile.Read(folder, open);
        if (change(book) is { } problem) return problem;
        await TagBookFile.WriteAsync(folder, open, book);
        return null;
    });

    /// <summary>For files that left the folder, so another file with the same name starts clean.</summary>
    public Task ForgetAsync(IReadOnlyCollection<string> paths) => ChangeKnownAsync(paths, book => book.Forget(paths));

    public Task RenameAsync(IReadOnlyDictionary<string, string> renamed) => ChangeKnownAsync([.. renamed.Keys], book => book.Rename(renamed));

    // Most files have no tags, and then there's nothing to save.
    private async Task ChangeKnownAsync(IReadOnlyCollection<string> paths, Action<TagBook> change)
    {
        if (paths.Count == 0 || (await ReadAsync()).Book is not { } now || !paths.Any(now.Knows)) return;
        await ChangeAsync(book =>
        {
            change(book);
            return null;
        });
    }

    private async Task<string?> TryAsync(Func<string, OpenVault?, Task<string?>> work)
    {
        try { return await vault.WithFolderAsync(work); }
        catch (InvalidDataException) { return $"Amy can't read your tags. Restore {TagBookFile.Name} in the secret folder from a backup, or delete it to start over."; }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { return "Windows wouldn't let Amy save the tags. Try again."; }
    }
}
