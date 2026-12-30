using System.Buffers.Binary;
using System.Security.Cryptography;

namespace Amiki.Desktop.Encryption;

/// <summary>
/// Encrypts one file, piece by piece, with AES-256-GCM. Each piece is tied to this file, to what it
/// is and to its position, so pieces that were changed, swapped or removed don't open.
/// </summary>
public sealed class PieceCipher : IDisposable
{
    public const int TagSize = 16;

    private readonly AesGcm _aes;
    private readonly byte[] _start;

    /// <param name="start">The file's first bytes. They aren't secret, but any change to them is noticed.</param>
    public PieceCipher(VaultKey key, ReadOnlySpan<byte> salt, byte[] start)
    {
        var fileKey = key.ForFile(salt);
        _aes = new AesGcm(fileKey, TagSize);
        _start = start;
        CryptographicOperations.ZeroMemory(fileKey);
    }

    /// <param name="sealedPiece">Room for the piece and its tag.</param>
    public void Seal(PieceKind kind, long index, ReadOnlySpan<byte> plain, Span<byte> sealedPiece) =>
        _aes.Encrypt(Nonce(kind, index), plain, sealedPiece[..plain.Length], sealedPiece.Slice(plain.Length, TagSize), _start);

    /// <summary>Throws <see cref="InvalidDataException"/> when anything about the piece is off.</summary>
    public void Open(PieceKind kind, long index, ReadOnlySpan<byte> sealedPiece, Span<byte> plain)
    {
        var length = sealedPiece.Length - TagSize;
        try { _aes.Decrypt(Nonce(kind, index), sealedPiece[..length], sealedPiece[length..], plain[..length], _start); }
        catch (AuthenticationTagMismatchException ex) { throw new InvalidDataException("This encrypted file is damaged, or belongs to another key.", ex); }
    }

    // Never the same twice for one file key, which GCM depends on: a file is written once and has its own key.
    private static byte[] Nonce(PieceKind kind, long index)
    {
        var nonce = new byte[12];
        nonce[0] = (byte)kind;
        BinaryPrimitives.WriteInt64LittleEndian(nonce.AsSpan(4), index);
        return nonce;
    }

    public void Dispose() => _aes.Dispose();
}
