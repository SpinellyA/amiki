namespace Amiki.Desktop.Activity;

/// <summary>Tells an Incognito window from a normal one. Their titles look the same.</summary>
public interface IIncognitoCheck
{
    bool IsIncognito(nint chromeWindow);
}
