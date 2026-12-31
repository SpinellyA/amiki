using Amiki.Contracts.Desktop;
using Amiki.Desktop.Tags;

namespace Amiki.Tests.Desktop;

public sealed class TagBookTests
{
    private readonly TagBook _book = new();

    [Fact]
    public void It_starts_with_generic_and_artist() =>
        Assert.Equal(["generic", "artist"], _book.Library().Categories.Select(c => c.Name));

    [Fact]
    public void A_space_starts_the_next_tag_and_a_category_can_be_said()
    {
        Assert.Null(_book.Add("a.jpg", "  Genshin_Impact artist:someone re:zero "));

        Assert.Equal(["genshin_impact", "re:zero", "someone"], _book.Of("a.jpg").Tags);
        Assert.Equal([new("genshin_impact", "generic", 1), new("re:zero", "generic", 1), new("someone", "artist", 1)], _book.Library().Tags);
    }

    [Fact]
    public void An_existing_tag_keeps_its_category_unless_you_say_another()
    {
        _book.Add("a.jpg", "artist:someone");
        _book.Add("b.jpg", "someone");
        Assert.Equal(new Tag("someone", "artist", 2), Assert.Single(_book.Library().Tags));

        _book.Add("b.jpg", "generic:someone");
        Assert.Equal("generic", Assert.Single(_book.Library().Tags).Category);
    }

    [Theory]
    [InlineData("")]
    [InlineData("fine -minus")]
    [InlineData("fine st*r")]
    [InlineData("fine a,b")]
    [InlineData("artist:")]
    public void One_bad_tag_means_none_are_added(string text)
    {
        Assert.NotNull(_book.Add("a.jpg", text));
        Assert.Empty(_book.Library().Tags);
        Assert.False(_book.Knows("a.jpg"));
    }

    [Theory]
    [InlineData("genshin_impact", "a b")]
    [InlineData("genshin_impact night", "b")]
    [InlineData("genshin_impact -night", "a")]
    [InlineData("-genshin_impact", "c d")]
    [InlineData("GENSHIN*", "a b")]
    [InlineData("artist:*", "a c")]
    [InlineData("artist:night", "")]
    [InlineData("genshin", "")]
    public void Searching(string query, string expected)
    {
        _book.Add("a", "genshin_impact artist:someone");
        _book.Add("b", "genshin_impact night");
        _book.Add("c", "artist:other");

        var fits = _book.Search(query);

        Assert.Equal(expected, string.Join(' ', new[] { "a", "b", "c", "d" }.Where(fits)));
    }

    [Fact]
    public void The_counter_goes_up_and_never_below_zero()
    {
        _book.Count("a.jpg", up: true);
        _book.Count("A.JPG", up: true);
        Assert.Equal(2, _book.Of("a.jpg").Count);
        for (var i = 0; i < 3; i++) _book.Count("a.jpg", up: false);
        Assert.Equal(0, _book.Of("a.jpg").Count);
    }

    [Fact]
    public void Categories_can_be_added_recolored_and_deleted()
    {
        Assert.Null(_book.SaveCategory(new("Voice Actor", TagColor.Green)));
        Assert.Null(_book.SaveCategory(new("voice_actor", TagColor.Pink)));
        Assert.Equal(new TagCategory("voice_actor", TagColor.Pink), _book.Library().Categories[^1]);
        Assert.NotNull(_book.SaveCategory(new("a:b", TagColor.Green)));
        Assert.NotNull(_book.SaveCategory(new("odd", (TagColor)99)));
        _book.Add("a.jpg", "voice_actor:mika");

        Assert.Null(_book.DeleteCategory("voice_actor"));
        Assert.NotNull(_book.DeleteCategory("generic"));

        Assert.Equal(new Tag("mika", "generic", 1), Assert.Single(_book.Library().Tags));
    }

    [Fact]
    public void Deleting_a_tag_takes_it_off_every_file()
    {
        _book.Add("a.jpg", "one two");
        _book.Add("b.jpg", "one");

        _book.DeleteTag("one");

        Assert.Equal(["two"], _book.Of("a.jpg").Tags);
        Assert.Equal(["two"], _book.Library().Tags.Select(t => t.Name));
    }

    [Fact]
    public void Files_can_take_over_each_others_names()
    {
        _book.Add("a.jpg", "first");
        _book.Add("a (2).jpg", "second");

        _book.Rename(new Dictionary<string, string> { ["a.jpg"] = "a (2).jpg", ["a (2).jpg"] = "a (3).jpg" });

        Assert.False(_book.Knows("a.jpg"));
        Assert.Equal(["first"], _book.Of("a (2).jpg").Tags);
        Assert.Equal(["second"], _book.Of("a (3).jpg").Tags);
    }
}
