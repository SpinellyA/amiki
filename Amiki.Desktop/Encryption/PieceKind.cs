namespace Amiki.Desktop.Encryption;

/// <summary>What a piece of an encrypted file holds. The numbers are part of the file format, so they can't change.</summary>
public enum PieceKind : byte
{
    Info = 0,
    Thumbnail = 1,
    Content = 2,
    /// <summary>Marked apart, so a file that was cut short is noticed.</summary>
    LastContent = 3,
}
