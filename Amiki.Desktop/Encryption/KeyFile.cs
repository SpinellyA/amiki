using System.Security.Cryptography;

namespace Amiki.Desktop.Encryption;

/// <summary>
/// The vault key, itself encrypted with your password. Safe to have lying around: guessing the
/// password means a million rounds of hashing per try. Changing the password only rewrites this.
/// </summary>
public sealed record KeyFile(int Version, int Rounds, byte[] Salt, byte[] Nonce, byte[] WrappedKey, byte[] Tag, byte[] Fingerprint)
{
    private const int DefaultRounds = 1_000_000;

    public static KeyFile Wrap(VaultKey key, string password)
    {
        var (salt, nonce) = (RandomNumberGenerator.GetBytes(32), RandomNumberGenerator.GetBytes(AesGcm.NonceByteSizes.MaxSize));
        var (wrapped, tag) = (new byte[VaultKey.Size], new byte[AesGcm.TagByteSizes.MaxSize]);
        var plain = key.Export();
        using var cipher = Cipher(password, salt, DefaultRounds);
        cipher.Encrypt(nonce, plain, wrapped, tag);
        CryptographicOperations.ZeroMemory(plain);
        return new(1, DefaultRounds, salt, nonce, wrapped, tag, key.Fingerprint());
    }

    /// <summary>The key, or null when the password is wrong.</summary>
    public VaultKey? Unwrap(string password)
    {
        var plain = new byte[VaultKey.Size];
        try
        {
            using var cipher = Cipher(password, Salt, Rounds);
            cipher.Decrypt(Nonce, WrappedKey, Tag, plain);
            return new VaultKey(plain);
        }
        catch (CryptographicException) { return null; }
        finally { CryptographicOperations.ZeroMemory(plain); }
    }

    public bool IsFor(VaultKey key) => CryptographicOperations.FixedTimeEquals(Fingerprint, key.Fingerprint());

    private static AesGcm Cipher(string password, byte[] salt, int rounds)
    {
        var bytes = Rfc2898DeriveBytes.Pbkdf2(password, salt, rounds, HashAlgorithmName.SHA512, VaultKey.Size);
        try { return new AesGcm(bytes, AesGcm.TagByteSizes.MaxSize); }
        finally { CryptographicOperations.ZeroMemory(bytes); }
    }
}
