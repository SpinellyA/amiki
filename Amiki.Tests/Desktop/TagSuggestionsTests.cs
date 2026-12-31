using Amiki.Contracts.Desktop;
using Amiki.Modules.Amy;

namespace Amiki.Tests.Desktop;

public sealed class TagSuggestionsTests
{
    private static readonly TagLibrary Library = new(
        [new("generic", TagColor.Blue), new("artist", TagColor.Red)],
        [new("bobcat", "generic", 9), new("cat_ears", "generic", 5), new("catherine", "artist", 2)]);

    [Theory]
    [InlineData("", "bobcat|cat_ears|catherine")]
    [InlineData("cat", "cat|cat_ears|catherine|bobcat")]
    [InlineData("cat_ears", "cat_ears")]
    [InlineData("Night -cat", "night -cat|night -cat_ears|night -catherine|night -bobcat")]
    [InlineData("artist:cat", "artist:cat|artist:catherine")]
    [InlineData("night ", "night|night bobcat|night cat_ears|night catherine")]
    public void What_you_typed_comes_first_then_ways_to_finish_it(string typed, string expected) =>
        Assert.Equal(expected.Split('|'), TagSuggestions.For(typed, Library));
}
