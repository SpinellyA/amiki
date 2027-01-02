namespace Amiki.Desktop.Activity;

/// <summary>An app or site that time is counted for.</summary>
/// <param name="Key">Saved with the time and with how you sorted it, so these can't change.</param>
public sealed record Subject(string Key, string Name)
{
    /// <summary>Everything private, as one. No sites or titles.</summary>
    public static readonly Subject Incognito = new("incognito", "🙈 Incognito");

    /// <summary>Chrome when the site isn't known: new tabs, settings, files.</summary>
    public static readonly Subject OtherPages = new("chrome", "Chrome, other pages");

    public static Subject App(string program, string name) => new($"app:{program.ToLowerInvariant()}", name);

    /// <summary>The site an address belongs to, or null when it isn't a website. Shorts count apart from the rest of YouTube.</summary>
    public static Subject? Site(string address)
    {
        if (!Uri.TryCreate(address, UriKind.Absolute, out var uri) || uri.Scheme is not ("http" or "https")) return null;
        var host = uri.Host.ToLowerInvariant();
        foreach (var start in new[] { "www.", "m." })
            if (host.StartsWith(start) && host.Count(c => c == '.') > 1) host = host[start.Length..];
        return host == "youtube.com" && uri.AbsolutePath.StartsWith("/shorts/")
            ? new("site:youtube.com/shorts", "YouTube Shorts")
            : new($"site:{host}", host);
    }
}
