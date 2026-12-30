namespace Amiki.Desktop.Encryption;

/// <summary>
/// How an encrypted file is laid out:
///   start      48 bytes: "AMYLOCK1", 32 random bytes (the salt), size of the info, size of the thumbnail
///   info       its real path, size and date  (+ tag)
///   thumbnail  a small JPEG, or nothing      (+ tag)
///   content    in pieces of 1 MB             (+ tag each), so any part can be read without the rest
/// </summary>
public static class LockedFileFormat
{
    public const string Extension = ".amylock";
    public const int SaltAt = 8;
    public const int SaltSize = 32;
    public const int InfoSizeAt = 40;
    public const int ThumbnailSizeAt = 44;
    public const int StartSize = 48;
    public const int PieceSize = 1024 * 1024;

    /// <summary>More than any real info or thumbnail; a damaged size isn't believed.</summary>
    public const int MaxDetailSize = 4 * 1024 * 1024;

    public static ReadOnlySpan<byte> Magic => "AMYLOCK1"u8;

    /// <summary>An empty file still has one (empty) piece.</summary>
    public static long Pieces(long bytes) => Math.Max(1, (bytes + PieceSize - 1) / PieceSize);

    public static PieceKind KindOf(long piece, long pieces) => piece == pieces - 1 ? PieceKind.LastContent : PieceKind.Content;
}
