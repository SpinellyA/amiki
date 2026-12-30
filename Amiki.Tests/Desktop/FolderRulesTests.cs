using Amiki.Desktop.Files;

namespace Amiki.Tests.Desktop;

/// <summary>The safeguard against locking the wrong folder. Only looks at paths; nothing here touches a file.</summary>
public class FolderRulesTests
{
    private static readonly FolderRules Rules = new(new ProtectedPlaces(
        OffLimits: [@"C:\Windows", @"C:\Program Files", @"C:\Users\me\AppData", @"C:\Users\me\OneDrive"],
        NotDirectly: [@"C:\Users\me", @"C:\Users\me\Documents", @"D:\Downloads"]));

    [Theory]
    [InlineData(null)]
    [InlineData("  ")]
    [InlineData("Vault")]
    [InlineData(@"C:Vault")]
    [InlineData(@"\Vault")]
    [InlineData(@"\\server\share\Vault")]
    [InlineData(@"\\?\C:\Windows")]
    [InlineData(@"C:\Va|ult")]
    [InlineData(@"C:\Vault:hidden")]
    public void Only_a_full_path_on_this_pc_will_do(string? path) => Assert.NotNull(Rules.Problem(path));

    [Theory]
    [InlineData(@"C:\")]
    [InlineData(@"D:\")]
    [InlineData(@"C:\Vault\..")]
    [InlineData(@"C:\Users")]
    [InlineData(@"C:\Users\me")]
    [InlineData(@"c:\users\ME\")]
    [InlineData(@"C:\Users\me\Documents")]
    [InlineData(@"C:\Users\me\Documents\Vault\..")]
    [InlineData(@"D:\Downloads")]
    [InlineData(@"C:\Windows")]
    [InlineData(@"C:\Windows\Vault")]
    [InlineData(@"C:/Windows/Vault")]
    [InlineData(@"C:\Program Files\Game")]
    [InlineData(@"C:\Users\me\AppData\Local\Vault")]
    [InlineData(@"C:\Users\me\OneDrive\Vault")]
    public void Places_with_ordinary_things_in_them_are_refused(string path) => Assert.NotNull(Rules.Problem(path));

    [Theory]
    [InlineData(@"D:\AmikiTestVault")]
    [InlineData(@"C:\Users\me\Documents\Vault")]
    [InlineData(@"C:\WindowsVault")]
    public void A_folder_of_its_own_is_fine(string path) => Assert.Null(Rules.Problem(path));

    [Fact]
    public void This_pcs_real_places_are_refused()
    {
        var rules = new FolderRules(ProtectedPlaces.OnThisPc());
        Environment.SpecialFolder[] places =
        [
            Environment.SpecialFolder.Windows, Environment.SpecialFolder.ProgramFiles, Environment.SpecialFolder.UserProfile,
            Environment.SpecialFolder.Desktop, Environment.SpecialFolder.MyDocuments, Environment.SpecialFolder.LocalApplicationData,
        ];

        Assert.All(places.Select(Environment.GetFolderPath).Append(KnownFolders.Downloads), p => Assert.NotNull(rules.Problem(p)));
    }
}
