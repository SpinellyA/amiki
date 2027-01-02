using System.Net.Http.Json;
using System.Text.Json;
using Amiki.Data;
using Amiki.Domain.Activity;
using Amiki.Modules.Assistant;

namespace Amiki.Modules.Amy;

/// <summary>
/// Carries Amy's activity summary from this PC to your account, so Amiki's chat knows it on every
/// device. Amy can't do it herself: only this browser is signed in. Switching activity off in
/// Amiki's settings deletes what was stored.
/// </summary>
public sealed class ActivitySharing(DesktopHelper desktop, IAmyConnection connection, AssistantSettingsStore settings, Api api)
{
    private static readonly string Address = $"api/shared-activity/{SharedActivity.SingleId}";

    private readonly SemaphoreSlim _turn = new(1, 1);

    /// <summary>What the server has as far as we know: the days as JSON, "" for nothing, null when not known.</summary>
    private string? _stored;

    public async Task SyncAsync()
    {
        if (!connection.Allowed) return;
        await _turn.WaitAsync();
        try
        {
            if (settings.Current.SeeActivity) await SendAsync();
            else await RemoveAsync();
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException) { /* offline: the next time works */ }
        finally { _turn.Release(); }
    }

    private async Task SendAsync()
    {
        // Without her code this isn't the PC she's on, so there's no point asking.
        if (await connection.CodeAsync() is null || (await desktop.ActivitySummaryAsync()).Value is not { } days) return;
        var json = JsonSerializer.Serialize(days, Api.Json);
        if (json == _stored) return;
        using var response = await api.Http.PutAsJsonAsync(Address, new SharedActivity { Days = days }, Api.Json);
        _stored = response.IsSuccessStatusCode ? json : null;
    }

    private async Task RemoveAsync()
    {
        if (_stored == "") return;
        using var response = await api.Http.DeleteAsync(Address);
        _stored = response.IsSuccessStatusCode ? "" : null;
    }
}
