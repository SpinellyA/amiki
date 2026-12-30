using System.Security.Cryptography;

namespace Amiki.Desktop.Encryption;

/// <summary>
/// The random key behind everything in the secret folder. It's never used on a file directly: each
/// file gets its own key made from this one. Only in memory while unlocked, and wiped on locking.
/// </summary>
public sealed class VaultKey : IDisposable
{
    public const int Size = 32;

    private readonly Lock _lock = new();
    private readonly byte[] _bytes;
    private bool _wiped;

    public VaultKey(ReadOnlySpan<byte> bytes)
    {
        if (bytes.Length != Size) throw new ArgumentException("A key is 32 bytes.", nameof(bytes));
        _bytes = bytes.ToArray();
    }

    public static VaultKey New()
    {
        Span<byte> bytes = stackalloc byte[Size];
        RandomNumberGenerator.Fill(bytes);
        return new VaultKey(bytes);
    }

    /// <summary>Says which key this is without giving it away, to check a recovery key.</summary>
    public byte[] Fingerprint() => Derive([], "amy fingerprint"u8);

    /// <param name="salt">Random, and different for every file.</param>
    public byte[] ForFile(ReadOnlySpan<byte> salt) => Derive(salt, "amy file"u8);

    public byte[] Export()
    {
        lock (_lock)
        {
            ObjectDisposedException.ThrowIf(_wiped, this);
            return [.. _bytes];
        }
    }

    // Under the lock, because a key that's being wiped would be all zeros: anyone could open that file.
    private byte[] Derive(ReadOnlySpan<byte> salt, ReadOnlySpan<byte> purpose)
    {
        var derived = new byte[Size];
        lock (_lock)
        {
            ObjectDisposedException.ThrowIf(_wiped, this);
            HKDF.DeriveKey(HashAlgorithmName.SHA256, _bytes, derived, salt, purpose);
        }
        return derived;
    }

    public void Dispose()
    {
        lock (_lock)
        {
            CryptographicOperations.ZeroMemory(_bytes);
            _wiped = true;
        }
    }
}
