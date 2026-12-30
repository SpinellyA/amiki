using System.Diagnostics.CodeAnalysis;
using Amiki.Contracts.Desktop;
using Amiki.Desktop.Encryption;
using Amiki.Desktop.Thumbnails;

namespace Amiki.Desktop.Files;

/// <summary>The only two places Amy can look in, each checked again every time it's asked for.</summary>
public sealed class Places(
    SecretFolder secret, Vault vault, DesktopOptions options, IThumbnailMaker thumbnails, IFileOpener opener, ViewTickets tickets, TemporaryCopies copies)
{
    /// <summary>A place's files, or why they can't be reached right now.</summary>
    public bool TryGet(FilePlace place, [NotNullWhen(true)] out IFolderFiles? files, [NotNullWhen(false)] out string? problem)
    {
        files = null;
        if (place == FilePlace.Downloads)
        {
            problem = Directory.Exists(options.Downloads) ? null : "The Downloads folder isn't there.";
            if (problem is null) files = Plain(options.Downloads);
        }
        else if (secret.TryGet(out var folder, out problem))
        {
            if (vault.StateOf(folder) == EncryptionState.Off) files = Plain(folder);
            else if (vault.TryGet(out var open, out problem))
            {
                vault.Touch();
                files = new EncryptedFiles(open, tickets, copies, opener);
            }
        }
        return files is not null;
    }

    private PlainFiles Plain(string folder) => new(folder, thumbnails, opener);
}
