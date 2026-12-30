namespace Amiki.Desktop.Thumbnails;

public interface IThumbnailMaker
{
    /// <summary>A small JPEG of what's in the file, or null when Windows can't make one.</summary>
    Task<byte[]?> MakeAsync(string path, CancellationToken ct);
}
