namespace Amiki.Contracts.Desktop;

/// <summary>One file or folder, as the explorer shows it.</summary>
/// <param name="Path">From the top of its place, with forward slashes: "Trip/beach.jpg".</param>
/// <param name="Marks">Its tags and counter. Only files in the secret folder have them.</param>
public sealed record FolderEntry(string Name, string Path, bool IsFolder, long Bytes, DateTime ChangedAt, FileMarks? Marks = null)
{
    private static readonly Dictionary<string, FileKind> Kinds = new(StringComparer.OrdinalIgnoreCase);

    static FolderEntry()
    {
        Add(FileKind.Picture, ".jpg", ".jpeg", ".png", ".gif", ".webp", ".bmp", ".heic", ".avif", ".tif", ".tiff");
        Add(FileKind.Video, ".mp4", ".mkv", ".mov", ".avi", ".webm", ".wmv", ".m4v");
        Add(FileKind.Music, ".mp3", ".m4a", ".wav", ".flac", ".ogg");
        Add(FileKind.Document, ".pdf", ".txt", ".md", ".epub", ".docx", ".pptx", ".xlsx");
    }

    public FileKind Kind => KindOf(Name);

    public static FileKind KindOf(string name) => Kinds.GetValueOrDefault(System.IO.Path.GetExtension(name));

    private static void Add(FileKind kind, params string[] extensions)
    {
        foreach (var extension in extensions) Kinds[extension] = kind;
    }
}
