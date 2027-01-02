using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;

namespace Amiki.Desktop.Activity;

/// <summary>Asks Windows which window is in front and whether anyone is using the PC.</summary>
[SupportedOSPlatform("windows")]
public sealed class WindowsScreen(IIncognitoCheck incognito) : IScreen
{
    private const uint AskOnlyItsName = 0x1000;
    private const int ExecutionState = 16;
    private const uint DisplayRequired = 2;

    // Store apps all sit inside a window of this program.
    private const string StoreAppFrame = "ApplicationFrameHost.exe";

    private static readonly HashSet<string> LockScreens = new(StringComparer.OrdinalIgnoreCase) { "LockApp.exe", "LogonUI.exe" };

    private readonly Dictionary<string, string> _names = new(StringComparer.OrdinalIgnoreCase);

    public ScreenMoment? Look()
    {
        var window = GetForegroundWindow();
        if (window == 0 || PathOf(window) is not { } path) return null;
        var program = Path.GetFileName(path);
        if (LockScreens.Contains(program) || program.EndsWith(".scr", StringComparison.OrdinalIgnoreCase)) return null;

        var moment = new ScreenMoment(program, NameOf(path), TitleOf(window), Incognito: false, Idle(), IsKeptOn());
        return moment.IsChrome ? moment with { Incognito = incognito.IsIncognito(window) } : moment;
    }

    private static string? PathOf(nint window)
    {
        GetWindowThreadProcessId(window, out var process);
        var path = PathOf(process);
        if (path is null || !Path.GetFileName(path).Equals(StoreAppFrame, StringComparison.OrdinalIgnoreCase)) return path;

        EnumChildWindows(window, (child, _) =>
        {
            GetWindowThreadProcessId(child, out var inside);
            if (inside == process) return true;
            path = PathOf(inside) ?? path;
            return false;
        }, 0);
        return path;
    }

    private static string? PathOf(uint process)
    {
        var handle = OpenProcess(AskOnlyItsName, false, process);
        if (handle == 0) return null;
        try
        {
            var text = new char[1024];
            var length = text.Length;
            return QueryFullProcessImageName(handle, 0, text, ref length) ? new string(text, 0, length) : null;
        }
        finally { CloseHandle(handle); }
    }

    private string NameOf(string path)
    {
        if (_names.TryGetValue(path, out var known)) return known;
        string? described = null;
        try { described = FileVersionInfo.GetVersionInfo(path).FileDescription; }
        catch (IOException) { /* its file name will do */ }
        return _names[path] = string.IsNullOrWhiteSpace(described) ? Path.GetFileNameWithoutExtension(path) : described.Trim();
    }

    private static string TitleOf(nint window)
    {
        var text = new char[1024];
        return new string(text, 0, GetWindowText(window, text, text.Length));
    }

    private static TimeSpan Idle()
    {
        var last = new LastInput { Size = (uint)Marshal.SizeOf<LastInput>() };
        // Both are 32-bit counters that start over after 49 days; subtracting this way survives that.
        return GetLastInputInfo(ref last) ? TimeSpan.FromMilliseconds(unchecked((uint)Environment.TickCount - last.Time)) : TimeSpan.Zero;
    }

    private static bool IsKeptOn() =>
        CallNtPowerInformation(ExecutionState, 0, 0, out var state, sizeof(uint)) == 0 && (state & DisplayRequired) != 0;

    [StructLayout(LayoutKind.Sequential)]
    private struct LastInput
    {
        public uint Size;
        public uint Time;
    }

    private delegate bool WindowCallback(nint window, nint data);

    [DllImport("user32.dll")]
    private static extern nint GetForegroundWindow();

    [DllImport("user32.dll")]
    private static extern uint GetWindowThreadProcessId(nint window, out uint process);

    [DllImport("user32.dll")]
    private static extern bool EnumChildWindows(nint window, WindowCallback callback, nint data);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int GetWindowText(nint window, [Out] char[] text, int size);

    [DllImport("user32.dll")]
    private static extern bool GetLastInputInfo(ref LastInput info);

    [DllImport("kernel32.dll")]
    private static extern nint OpenProcess(uint access, bool inherit, uint process);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
    private static extern bool QueryFullProcessImageName(nint process, int flags, [Out] char[] text, ref int size);

    [DllImport("kernel32.dll")]
    private static extern bool CloseHandle(nint handle);

    [DllImport("powrprof.dll")]
    private static extern int CallNtPowerInformation(int level, nint input, int inputSize, out uint state, int stateSize);
}
