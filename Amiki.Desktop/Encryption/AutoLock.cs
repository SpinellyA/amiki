namespace Amiki.Desktop.Encryption;

/// <summary>
/// Locks the secret folder when you haven't used it for a while and when Amy stops, and clears
/// away temporary copies.
/// </summary>
public sealed class AutoLock(Vault vault, EncryptionJob job, TemporaryCopies copies) : BackgroundService
{
    public static readonly TimeSpan After = TimeSpan.FromMinutes(30);

    protected override async Task ExecuteAsync(CancellationToken stopping)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromMinutes(1));
        do await CheckAsync();
        while (await timer.WaitForNextTickAsync(stopping));
    }

    public async Task CheckAsync()
    {
        if (vault.Idle is null) copies.Clear();
        else if (job.Running) vault.Touch();
        else if (vault.Idle > After) await vault.LockAsync();
    }

    public override async Task StopAsync(CancellationToken ct)
    {
        await job.PauseAsync();
        await vault.LockAsync();
        await base.StopAsync(ct);
    }
}
