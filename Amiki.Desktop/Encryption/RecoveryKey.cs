using System.Security.Cryptography;
using System.Text;

namespace Amiki.Desktop.Encryption;

/// <summary>
/// The vault key written out for a person to keep: "7K2M-Q9XT-...". Because it is the key itself, it
/// opens the files even when the password and both key files are lost.
/// </summary>
public static class RecoveryKey
{
    // No I, L, O or U, so nothing on paper can be mistaken for something else.
    private const string Letters = "0123456789ABCDEFGHJKMNPQRSTVWXYZ";
    private const int CheckSize = 3;
    private const int Length = (VaultKey.Size + CheckSize) * 8 / 5;

    public static string Write(VaultKey key)
    {
        var bytes = key.Export();
        byte[] all = [.. bytes, .. Check(bytes)];
        var text = new StringBuilder();
        for (var i = 0; i < Length; i++)
        {
            if (i > 0 && i % 4 == 0) text.Append('-');
            text.Append(Letters[Five(all, i)]);
        }
        return text.ToString();
    }

    /// <summary>The key, or null when this isn't a recovery key or has a typo in it.</summary>
    public static VaultKey? Read(string text)
    {
        var letters = text.ToUpperInvariant().Where(c => c != '-' && !char.IsWhiteSpace(c))
            .Select(c => Letters.IndexOf(c switch { 'O' => '0', 'I' or 'L' => '1', _ => c })).ToList();
        if (letters.Count != Length || letters.Contains(-1)) return null;

        var all = new byte[VaultKey.Size + CheckSize];
        for (var bit = 0; bit < all.Length * 8; bit++)
            if ((letters[bit / 5] >> (4 - bit % 5) & 1) == 1) all[bit / 8] |= (byte)(0x80 >> bit % 8);

        var bytes = all[..VaultKey.Size];
        return Check(bytes).AsSpan().SequenceEqual(all.AsSpan(VaultKey.Size)) ? new VaultKey(bytes) : null;
    }

    // The i-th group of five bits.
    private static int Five(byte[] bytes, int i)
    {
        var value = 0;
        for (var bit = i * 5; bit < i * 5 + 5; bit++) value = value << 1 | bytes[bit / 8] >> (7 - bit % 8) & 1;
        return value;
    }

    private static byte[] Check(byte[] key) => SHA256.HashData([.. "amy recovery"u8, .. key])[..CheckSize];
}
