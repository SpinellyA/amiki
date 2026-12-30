using Microsoft.Win32;

namespace Amiki.Desktop.App;

/// <summary>Whether Windows starts Amy when you sign in. It's in Windows' own list, so Task Manager shows it too.</summary>
public static class StartWithWindows
{
    private const string List = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string Name = "Amy";

    public static bool IsOn
    {
        get
        {
            using var list = Registry.CurrentUser.OpenSubKey(List);
            return list?.GetValue(Name) is not null;
        }
    }

    public static void Set(bool on)
    {
        using var list = Registry.CurrentUser.CreateSubKey(List);
        if (on) list.SetValue(Name, $"\"{Environment.ProcessPath}\" --background");
        else list.DeleteValue(Name, throwOnMissingValue: false);
    }
}
