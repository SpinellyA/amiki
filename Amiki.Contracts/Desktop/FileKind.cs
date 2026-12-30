namespace Amiki.Contracts.Desktop;

public enum FileKind
{
    /// <summary>Everything not known to be safe to open: programs, scripts, shortcuts, archives...</summary>
    Other,
    Picture,
    Video,
    Music,
    Document,
}
