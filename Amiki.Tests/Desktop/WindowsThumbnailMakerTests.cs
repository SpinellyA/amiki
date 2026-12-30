using Amiki.Desktop.Thumbnails;

namespace Amiki.Tests.Desktop;

/// <summary>Asks the real Windows for a thumbnail. Does nothing on other systems, where Amy doesn't run.</summary>
public class WindowsThumbnailMakerTests
{
    // A 1x1 picture, as small as a PNG gets.
    private const string TinyPng = "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mNk+M9QDwADhgGAWjR9awAAAABJRU5ErkJggg==";

    [Fact]
    public async Task Pictures_get_a_jpeg_and_nonsense_gets_nothing()
    {
        if (!OperatingSystem.IsWindows()) return;
        var picture = Path.Combine(Path.GetTempPath(), $"amiki-{Guid.NewGuid():N}.png");
        var nonsense = Path.ChangeExtension(picture, ".mp4");
        await File.WriteAllBytesAsync(picture, Convert.FromBase64String(TinyPng));
        await File.WriteAllTextAsync(nonsense, "not a video");
        try
        {
            var maker = new WindowsThumbnailMaker();

            var jpeg = await maker.MakeAsync(picture, CancellationToken.None);

            Assert.NotNull(jpeg);
            Assert.Equal([0xFF, 0xD8], jpeg[..2]);
            Assert.Null(await maker.MakeAsync(nonsense, CancellationToken.None));
        }
        finally
        {
            File.Delete(picture);
            File.Delete(nonsense);
        }
    }
}
