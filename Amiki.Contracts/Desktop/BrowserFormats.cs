namespace Amiki.Contracts.Desktop;

/// <summary>Files a browser can show by itself. Everything else needs a program on the PC.</summary>
public static class BrowserFormats
{
    private static readonly Dictionary<string, string> ContentTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        [".jpg"] = "image/jpeg", [".jpeg"] = "image/jpeg", [".png"] = "image/png", [".gif"] = "image/gif",
        [".webp"] = "image/webp", [".bmp"] = "image/bmp", [".avif"] = "image/avif",
        [".mp4"] = "video/mp4", [".m4v"] = "video/mp4", [".mov"] = "video/mp4", [".webm"] = "video/webm", [".mkv"] = "video/webm",
        [".mp3"] = "audio/mpeg", [".m4a"] = "audio/mp4", [".wav"] = "audio/wav", [".flac"] = "audio/flac", [".ogg"] = "audio/ogg",
        [".pdf"] = "application/pdf", [".txt"] = "text/plain; charset=utf-8", [".md"] = "text/plain; charset=utf-8",
    };

    public static string? ContentTypeOf(string name) => ContentTypes.GetValueOrDefault(Path.GetExtension(name));
}
