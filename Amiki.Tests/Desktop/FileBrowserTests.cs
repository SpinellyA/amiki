using Amiki.Contracts.Desktop;
using Amiki.Desktop.Files;

namespace Amiki.Tests.Desktop;

/// <summary>Paths come from the browser, so none of them may lead outside the folder they're for.</summary>
public sealed class FileBrowserTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), $"amiki-browse-{Guid.NewGuid():N}");
    private readonly string _top;

    public FileBrowserTests()
    {
        _top = Path.Combine(_root, "Top");
        Directory.CreateDirectory(Path.Combine(_top, "Trip"));
        File.WriteAllText(Path.Combine(_top, "Trip", "beach.jpg"), "x");
        File.WriteAllText(Path.Combine(_top, "notes.txt"), "x");
        File.WriteAllText(Path.Combine(_top, "movie.mp4.crdownload"), "half");
        File.WriteAllText(Path.Combine(_root, "outside.txt"), "mine");
    }

    public void Dispose() => Directory.Delete(_root, recursive: true);

    [Fact]
    public void Listing_shows_folders_first_and_leaves_out_unfinished_and_hidden_files()
    {
        var hidden = Path.Combine(_top, SecretFolder.MarkerName);
        File.WriteAllText(hidden, "x");
        File.SetAttributes(hidden, FileAttributes.Hidden);

        Assert.Equal(["Trip", "notes.txt"], FileBrowser.List(_top, "")!.Select(e => e.Name));
        Assert.Equal("Trip/beach.jpg", Assert.Single(FileBrowser.List(_top, "Trip")!).Path);
    }

    [Fact]
    public void A_listed_path_finds_its_file() =>
        Assert.Equal(Path.Combine(_top, "Trip", "beach.jpg"), FileBrowser.Find(_top, "Trip/beach.jpg")!.FullName);

    [Theory]
    [InlineData("")]
    [InlineData(".")]
    [InlineData("..")]
    [InlineData("../outside.txt")]
    [InlineData(@"..\outside.txt")]
    [InlineData("Trip/../../outside.txt")]
    [InlineData("Trip/.. /../outside.txt")]
    [InlineData(@"Trip\beach.jpg")]
    [InlineData("/Trip/beach.jpg")]
    [InlineData("C:/Windows/notepad.exe")]
    [InlineData("C:")]
    [InlineData("notes.txt:stream")]
    [InlineData("notes.txt.")]
    [InlineData("notes.txt/more")]
    [InlineData("gone.txt")]
    public void Anything_else_finds_nothing(string path)
    {
        Assert.Null(FileBrowser.Find(_top, path));
        if (path.Length > 0) Assert.Null(FileBrowser.List(_top, path));
    }

    [Fact]
    public void A_full_path_finds_nothing() => Assert.Null(FileBrowser.Find(_top, Path.Combine(_root, "outside.txt")));

    [Fact]
    public void A_link_inside_the_folder_doesnt_open_a_way_out()
    {
        if (!OperatingSystem.IsWindows()) return;
        var elsewhere = Directory.CreateDirectory(Path.Combine(_root, "Elsewhere")).FullName;
        File.WriteAllText(Path.Combine(elsewhere, "private.txt"), "mine");
        var link = Path.Combine(_top, "Link");
        // A junction: the kind of link anyone can make without admin rights.
        using (var mklink = System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("cmd.exe", $"/c mklink /J \"{link}\" \"{elsewhere}\"") { CreateNoWindow = true })!)
            mklink.WaitForExit();
        Assert.True(File.Exists(Path.Combine(link, "private.txt")));

        Assert.DoesNotContain(FileBrowser.List(_top, "")!, e => e.Name == "Link");
        Assert.Null(FileBrowser.List(_top, "Link"));
        Assert.Null(FileBrowser.Find(_top, "Link/private.txt"));
        Directory.Delete(link);
    }

    [Theory]
    [InlineData("beach.JPG", FileKind.Picture)]
    [InlineData("lecture.pdf", FileKind.Document)]
    [InlineData("setup.exe", FileKind.Other)]
    [InlineData("photo.jpg.exe", FileKind.Other)]
    [InlineData("macro.docm", FileKind.Other)]
    [InlineData("page.html", FileKind.Other)]
    [InlineData("README", FileKind.Other)]
    public void Only_known_harmless_types_count_as_something_to_look_at(string name, FileKind kind) => Assert.Equal(kind, FolderEntry.KindOf(name));
}
