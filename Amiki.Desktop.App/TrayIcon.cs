using System.Drawing;
using System.Windows.Forms;
using Amiki.Contracts.Desktop;
using Amiki.Desktop.Encryption;
using Amiki.Desktop.Updates;
using Microsoft.Extensions.DependencyInjection;

namespace Amiki.Desktop.App;

/// <summary>Amy next to the clock: click to open her window, right-click for the menu.</summary>
public sealed class TrayIcon : IDisposable
{
    private readonly Vault _vault;
    private readonly EncryptionJob _job;
    private readonly Updater _updater;
    private readonly NotifyIcon _icon;
    private readonly ToolStripMenuItem _lock;
    private readonly ToolStripMenuItem _update;
    private readonly System.Windows.Forms.Timer _timer = new() { Interval = 2000 };
    private bool _updating;

    public TrayIcon(IServiceProvider amy, AmikiWebsite website, Action showWindow, Action quit)
    {
        (_vault, _job, _updater) = (amy.GetRequiredService<Vault>(), amy.GetRequiredService<EncryptionJob>(), amy.GetRequiredService<Updater>());
        _lock = new("Lock the secret folder", null, async (_, _) => await LockAsync());
        _update = new("Update Amy", null, (_, _) => StartUpdate());

        var menu = new ContextMenuStrip();
        menu.Items.AddRange([
            new ToolStripMenuItem("Open Amy", null, (_, _) => showWindow()) { Font = new Font(menu.Font, FontStyle.Bold) },
            new ToolStripMenuItem("Open Amiki", null, (_, _) => website.Open()),
            new ToolStripSeparator(),
            _lock,
            _update,
            new ToolStripSeparator(),
            new ToolStripMenuItem("Quit", null, (_, _) => quit()),
        ]);
        menu.Opening += (_, _) => Refresh();

        using var picture = typeof(TrayIcon).Assembly.GetManifestResourceStream("amy.ico")!;
        _icon = new NotifyIcon { Icon = new Icon(picture, SystemInformation.SmallIconSize), ContextMenuStrip = menu, Visible = true };
        _icon.MouseClick += (_, e) => { if (e.Button == MouseButtons.Left) showWindow(); };
        _timer.Tick += (_, _) => Refresh();
        _timer.Start();
        Refresh();
    }

    public void Say(string title, string text) => _icon.ShowBalloonTip(5000, title, text, ToolTipIcon.None);

    private void Refresh()
    {
        var about = _updater.Info;
        _lock.Enabled = _vault.Idle is not null;
        _update.Enabled = !about.Updating;
        _icon.Text = about.Updating ? "Amy · Updating"
            : _job.Progress is { Running: true } run ? $"Amy · {(run.Work == EncryptionWork.Encrypt ? "Encrypting" : "Decrypting")} {run.DoneFiles} of {run.Files}"
            : _vault.Idle is not null ? "Amy · Secret folder unlocked"
            : "Amy";

        // Still here after an update ended, so it didn't work.
        if (_updating && !about.Updating && about.UpdateProblem is { } problem) Say("Amy wasn't updated", problem);
        _updating = about.Updating;
    }

    private async Task LockAsync()
    {
        await _job.PauseAsync();
        await _vault.LockAsync();
        Refresh();
    }

    private void StartUpdate()
    {
        if (_updater.Start() is { } problem) Say("Amy can't update right now", problem);
        else Say("Updating Amy", "She restarts by herself when it's done.");
        Refresh();
    }

    public void Dispose()
    {
        _timer.Dispose();
        _icon.Visible = false;
        _icon.ContextMenuStrip?.Dispose();
        _icon.Dispose();
    }
}
