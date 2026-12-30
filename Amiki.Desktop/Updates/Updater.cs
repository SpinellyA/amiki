using Amiki.Contracts.Desktop;
using Amiki.Desktop.Encryption;

namespace Amiki.Desktop.Updates;

/// <summary>Knows which Amy this is and starts an update, one at a time.</summary>
public sealed class Updater(IUpdateScript script, EncryptionJob job, IWindowState window)
{
    private readonly Lock _lock = new();
    private readonly Guid _run = Guid.NewGuid();
    private Task<string?> _update = Task.FromResult<string?>(null);

    public AmyInfo Info
    {
        get
        {
            var update = _update;
            return new(DesktopVersion.Current, _run, !update.IsCompleted, update.IsCompletedSuccessfully ? update.Result : null);
        }
    }

    /// <summary>Returns why not, or null when it's going.</summary>
    public string? Start()
    {
        lock (_lock)
        {
            if (!_update.IsCompleted) return null;
            if (job.Running) return "Pause the encryption first.";
            _update = script.RunAsync(window.IsOpen);
            return null;
        }
    }
}
