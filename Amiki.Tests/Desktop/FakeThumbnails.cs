using Amiki.Desktop.Thumbnails;

namespace Amiki.Tests.Desktop;

/// <summary>Hands out the same made-up thumbnail for everything, without asking Windows.</summary>
public sealed class FakeThumbnails : IThumbnailMaker
{
    public static readonly byte[] Jpeg = [0xFF, 0xD8, 1, 2, 3];

    public Task<byte[]?> MakeAsync(string path, CancellationToken ct) => Task.FromResult<byte[]?>(Jpeg);
}
