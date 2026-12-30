using System.Runtime.InteropServices;

namespace Amiki.Desktop.Thumbnails;

/// <summary>A picture Windows hands back. The order of the methods is Windows', so it can't change.</summary>
[ComImport, Guid("091162A4-BC96-411F-AAE8-C5122CD03363"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
internal interface ISharedBitmap
{
    void GetSharedBitmap(out nint bitmap);
    void GetSize(out long size);
    void GetFormat(out int format);
    void InitializeBitmap(nint bitmap, int format);

    /// <summary>Gives us our own copy, which we have to delete.</summary>
    void Detach(out nint bitmap);
}
