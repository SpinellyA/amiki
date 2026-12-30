namespace Amiki.Contracts.Desktop;

/// <summary>What Amy did when asked to open a file.</summary>
public enum OpenedAs
{
    /// <summary>Opened in the program Windows uses for it.</summary>
    InWindows,
    /// <summary>Only shown in its folder: Amy doesn't run programs.</summary>
    ShownInFolder,
    /// <summary>Ready to be shown on Amiki's page, straight from the encrypted file.</summary>
    InAmiki,
    /// <summary>Decrypted to a temporary, read-only copy and opened from there.</summary>
    TemporaryCopy,
    /// <summary>Left alone: an encrypted program or unknown file has to be taken out first.</summary>
    NotOpened,
}
