using System.ComponentModel;
using System.Diagnostics;

namespace Amiki.Desktop.Updates;

/// <summary>Runs "install.ps1 -Update" from the folder Amy was installed from. Nothing in it comes from the web page.</summary>
public sealed class InstallerScript(DesktopOptions options) : IUpdateScript
{
    public async Task<string?> RunAsync(bool showWindow)
    {
        if (options.Source is not { } source) return "This Amy wasn't installed with install.ps1, so she can't update herself.";
        var script = Path.Combine(source, "install.ps1");
        if (!File.Exists(script)) return $"Amy's code isn't at {source} any more. Run install.ps1 from its new place once.";

        // Not from Amy's own folder: that would keep it in use while it's being replaced.
        var start = new ProcessStartInfo("powershell.exe") { WorkingDirectory = source, CreateNoWindow = true, UseShellExecute = false };
        foreach (var argument in new[] { "-NoProfile", "-NonInteractive", "-ExecutionPolicy", "Bypass", "-File", script, "-Update" })
            start.ArgumentList.Add(argument);
        if (showWindow) start.ArgumentList.Add("-ShowWindow");
        try
        {
            using var process = Process.Start(start)!;
            await process.WaitForExitAsync();
            return process.ExitCode == 0 ? null : @"The new version couldn't be built or installed, so this one stays. Details are in %LOCALAPPDATA%\AmikiDesktop\update.log.";
        }
        catch (Win32Exception) { return "Windows wouldn't start the installer."; }
    }
}
