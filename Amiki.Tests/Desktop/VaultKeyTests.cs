using Amiki.Desktop.Encryption;

namespace Amiki.Tests.Desktop;

public class VaultKeyTests
{
    [Fact]
    public void A_recovery_key_is_the_key_again_even_typed_sloppily()
    {
        using var key = VaultKey.New();
        var text = RecoveryKey.Write(key);
        var sloppy = text.ToLowerInvariant().Replace('-', ' ').Replace('0', 'o').Replace('1', 'l');

        Assert.Equal(56 + 13, text.Length);
        Assert.Equal(key.Export(), RecoveryKey.Read(text)!.Export());
        Assert.Equal(key.Export(), RecoveryKey.Read($"  {sloppy} ")!.Export());
    }

    [Fact]
    public void A_typo_in_a_recovery_key_is_noticed()
    {
        using var key = VaultKey.New();
        var text = RecoveryKey.Write(key);

        Assert.Null(RecoveryKey.Read((text[0] == 'A' ? "B" : "A") + text.Substring(1)));
        Assert.Null(RecoveryKey.Read(text.Substring(1)));
        Assert.Null(RecoveryKey.Read("just my password"));
    }

    [Fact]
    public void Only_the_password_unwraps_the_key()
    {
        using var key = VaultKey.New();
        var file = KeyFile.Wrap(key, "correct horse");

        Assert.Equal(key.Export(), file.Unwrap("correct horse")!.Export());
        Assert.Null(file.Unwrap("Correct horse"));
        Assert.True(file.IsFor(key));
        Assert.False(file.IsFor(VaultKey.New()));
    }
}
