namespace Amiki.Desktop.Encryption;

public sealed class NoRoomException() : IOException("The drive is too full: there has to be room for a second copy of the file while it's checked.");
