using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text.Json;
using static Amiki.Desktop.Encryption.LockedFileFormat;

namespace Amiki.Desktop.Encryption;

/// <summary>Writes an encrypted file. See <see cref="LockedFileFormat"/> for the layout.</summary>
public static class LockedFileWriter
{
    // The info is padded to a multiple of this, so its size doesn't give away how long the name is.
    private const int InfoStep = 256;

    /// <summary>Encrypts everything in <paramref name="plain"/> and returns its hash, to check the result against.</summary>
    /// <param name="progress">Told how many bytes were just done.</param>
    public static async Task<byte[]> WriteAsync(
        Stream plain, Stream locked, LockedFileInfo info, byte[]? thumbnail, VaultKey key, Action<long>? progress, CancellationToken ct)
    {
        var details = JsonSerializer.SerializeToUtf8Bytes(info);
        var padded = new byte[(details.Length + InfoStep - 1) / InfoStep * InfoStep];
        padded.AsSpan().Fill((byte)' '); // JSON ignores spaces at the end
        details.CopyTo(padded, 0);
        thumbnail ??= [];

        var start = new byte[StartSize];
        Magic.CopyTo(start);
        RandomNumberGenerator.Fill(start.AsSpan(SaltAt, SaltSize));
        BinaryPrimitives.WriteInt32LittleEndian(start.AsSpan(InfoSizeAt), padded.Length);
        BinaryPrimitives.WriteInt32LittleEndian(start.AsSpan(ThumbnailSizeAt), thumbnail.Length);

        using var cipher = new PieceCipher(key, start.AsSpan(SaltAt, SaltSize), start);
        await locked.WriteAsync(start, ct);
        await locked.WriteAsync(Seal(cipher, PieceKind.Info, padded), ct);
        await locked.WriteAsync(Seal(cipher, PieceKind.Thumbnail, thumbnail), ct);

        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA512);
        var (piece, sealedPiece) = (new byte[PieceSize], new byte[PieceSize + PieceCipher.TagSize]);
        var pieces = Pieces(info.Bytes);
        for (long i = 0; i < pieces; i++)
        {
            var size = (int)Math.Min(PieceSize, info.Bytes - i * PieceSize);
            await plain.ReadExactlyAsync(piece.AsMemory(0, size), ct);
            hash.AppendData(piece, 0, size);
            cipher.Seal(KindOf(i, pieces), i, piece.AsSpan(0, size), sealedPiece);
            await locked.WriteAsync(sealedPiece.AsMemory(0, size + PieceCipher.TagSize), ct);
            progress?.Invoke(size);
        }
        return hash.GetHashAndReset();
    }

    private static byte[] Seal(PieceCipher cipher, PieceKind kind, byte[] plain)
    {
        var sealedPiece = new byte[plain.Length + PieceCipher.TagSize];
        cipher.Seal(kind, 0, plain, sealedPiece);
        return sealedPiece;
    }
}
