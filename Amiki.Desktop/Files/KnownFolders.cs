using System.Runtime.InteropServices;

namespace Amiki.Desktop.Files;

/// <summary>Folders Windows knows but .NET doesn't list. Asking finds Downloads even if you moved it.</summary>
public static class KnownFolders
{
    private static readonly Guid DownloadsId = new("374DE290-123F-4565-9164-39C4925E467B");

    public static string Downloads
    {
        get
        {
            if (OperatingSystem.IsWindows() && SHGetKnownFolderPath(DownloadsId, 0, 0, out var found) == 0)
            {
                try { return Marshal.PtrToStringUni(found)!; }
                finally { Marshal.FreeCoTaskMem(found); }
            }
            return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads");
        }
    }

    [DllImport("shell32.dll")]
    private static extern int SHGetKnownFolderPath([MarshalAs(UnmanagedType.LPStruct)] Guid id, uint flags, nint token, out nint path);
}
