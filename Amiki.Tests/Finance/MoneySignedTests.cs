using Amiki.Domain.Finance;

namespace Amiki.Tests.Finance;

public class MoneySignedTests
{
    [Theory]
    [InlineData(120, "+₱120")]
    [InlineData(-120, "−₱120")]
    [InlineData(0, "₱0")]
    public void Only_a_real_change_gets_a_sign(int value, string expected) =>
        Assert.Equal(expected, Money.Signed(value));
}