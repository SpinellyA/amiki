using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;

namespace Amiki.Desktop.Thumbnails;

/// <summary>
/// The same thumbnails File Explorer shows, so videos and PDFs work too when Windows can preview
/// them. Windows is told not to store what it makes here: no copies of secret pictures are left behind.
/// </summary>
[SupportedOSPlatform("windows")]
public sealed class WindowsThumbnailMaker : IThumbnailMaker
{
    private const uint Size = 256;
    private const uint DontStore = 0x20;
    private const uint ScaleToSize = 0x40;

    private static readonly Guid ThumbnailCache = new("50EF4544-AC9F-4A8E-B21B-8A26180DB13F");
    private static readonly Guid ShellItem = typeof(IShellItem).GUID;

    // A few at a time: opening a folder of videos shouldn't make the PC crawl.
    private readonly SemaphoreSlim _turns = new(4);

    public async Task<byte[]?> MakeAsync(string path, CancellationToken ct)
    {
        await _turns.WaitAsync(ct);
        try { return await Task.Run(() => Make(path), ct); }
        catch (Exception ex) when (ex is COMException or ExternalException or ArgumentException or IOException) { return null; }
        finally { _turns.Release(); }
    }

    private static byte[]? Make(string path)
    {
        if (SHCreateItemFromParsingName(path, 0, ShellItem, out var item) != 0) return null;
        var windows = (IThumbnailCache)Activator.CreateInstance(Type.GetTypeFromCLSID(ThumbnailCache)!)!;
        if (windows.GetThumbnail(item, Size, DontStore | ScaleToSize, out var shared, 0, 0) != 0 || shared is null) return null;

        shared.Detach(out var bitmap);
        try
        {
            using var image = Image.FromHbitmap(bitmap);
            using var jpeg = new MemoryStream();
            image.Save(jpeg, ImageFormat.Jpeg);
            return jpeg.ToArray();
        }
        finally { DeleteObject(bitmap); }
    }

    [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
    private static extern int SHCreateItemFromParsingName(string path, nint context, in Guid id, out IShellItem item);

    [DllImport("gdi32.dll")]
    private static extern bool DeleteObject(nint handle);
}
