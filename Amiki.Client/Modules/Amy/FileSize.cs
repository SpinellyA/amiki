using System.Globalization;
using Amiki.Contracts.Desktop;

namespace Amiki.Modules.Amy;

public static class FileSize
{
    private static readonly string[] Units = ["B", "KB", "MB", "GB", "TB"];

    /// <summary>"3.1 GB", "840 KB": one decimal, and only for small numbers.</summary>
    public static string Format(long bytes)
    {
        var (size, unit) = ((double)bytes, 0);
        while (size >= 1024 && unit < Units.Length - 1) (size, unit) = (size / 1024, unit + 1);
        return size.ToString(size < 10 ? "0.#" : "0", CultureInfo.InvariantCulture) + " " + Units[unit];
    }

    /// <summary>"42 files · 3.1 GB", or "Empty".</summary>
    public static string Total(SecretFolderStatus folder) =>
        folder.Files == 0 ? "Empty" : $"{Count(folder.Files)} · {Format(folder.Bytes)}";

    public static string Count(int files) => $"{files} file{(files == 1 ? "" : "s")}";
}
