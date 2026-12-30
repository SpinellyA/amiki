namespace Amiki.Modules.Amy;

/// <summary>How these pages get to talk to Amy: from Amiki in a browser, or from her own window.</summary>
public interface IAmyConnection
{
    /// <summary>Whether the person looking may use her at all.</summary>
    bool Allowed { get; }

    bool InAmysWindow { get; }

    /// <summary>Runs before Amy's first page shows, to pick up her code if she just handed it over.</summary>
    ValueTask PrepareAsync();

    /// <summary>Her private code, or null when this place doesn't have it.</summary>
    ValueTask<string?> CodeAsync();
}
