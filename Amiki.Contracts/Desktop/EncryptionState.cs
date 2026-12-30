namespace Amiki.Contracts.Desktop;

public enum EncryptionState
{
    /// <summary>The secret folder holds ordinary files.</summary>
    Off,
    /// <summary>Encrypted, and Amy doesn't have the key until you type the password.</summary>
    Locked,
    /// <summary>Still encrypted on disk, but Amy has the key and can show what's inside.</summary>
    Unlocked,
}
