namespace Amiki.Desktop.Activity;

public interface IScreen
{
    /// <summary>Null when there's nothing to count, like on the lock screen.</summary>
    ScreenMoment? Look();
}
