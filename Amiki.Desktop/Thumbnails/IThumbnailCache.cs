using System.Runtime.InteropServices;

namespace Amiki.Desktop.Thumbnails;

/// <summary>The part of Windows that makes File Explorer's thumbnails.</summary>
[ComImport, Guid("F676C15D-596A-4CE2-8234-33996F445DB1"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
internal interface IThumbnailCache
{
    [PreserveSig]
    int GetThumbnail(IShellItem item, uint size, uint flags, out ISharedBitmap? bitmap, nint cacheFlags, nint id);
}
