using Amiki.Application.People;

namespace Amiki.Tests.People;

public class ViewableAccountsTests
{
    private static readonly AppUser Friend = AppUser.Invite("friend@gmail.com", new DateTime(2026, 10, 1));

    [Fact]
    public void Nobody_is_viewable_unless_listed() => Assert.False(new ViewableAccounts([]).Includes(Friend));

    [Fact]
    public void Only_the_listed_person_is_viewable()
    {
        var viewable = new ViewableAccounts([" Friend@Gmail.com ", ""]);

        Assert.True(viewable.Includes(Friend));
        Assert.False(viewable.Includes(AppUser.Invite("other@gmail.com", new DateTime(2026, 10, 1))));
    }
}
