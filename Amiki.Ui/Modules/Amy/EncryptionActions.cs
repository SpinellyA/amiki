using Amiki.Contracts.Desktop;
using MudBlazor;

namespace Amiki.Modules.Amy;

/// <summary>The dialogs around encrypting the secret folder.</summary>
public sealed class EncryptionActions(IDialogService dialogs, DesktopHelper desktop, ISnackbar snackbar)
{
    private static readonly DialogOptions Options = new() { MaxWidth = MaxWidth.ExtraSmall, FullWidth = true, CloseOnEscapeKey = true };

    // The recovery key is in this one: a stray click or Escape shouldn't make it vanish before it's saved.
    private static readonly DialogOptions Careful = Options with { CloseOnEscapeKey = false, BackdropClick = false };

    public async Task TurnOnAsync() => await (await dialogs.ShowAsync<TurnOnEncryptionDialog>("Encrypt the secret folder", Careful)).Result;

    public async Task ChangePasswordAsync(bool forgotten = false)
    {
        var parameters = new DialogParameters<ChangePasswordDialog> { { d => d.Forgotten, forgotten } };
        await (await dialogs.ShowAsync<ChangePasswordDialog>(forgotten ? "Set a new password" : "Change password", parameters, Options)).Result;
    }

    public Task ShowRecoveryKeyAsync() => dialogs.ShowAsync<RecoveryKeyDialog>("Recovery key", Options);

    /// <summary>Says exactly what's about to be encrypted, then starts.</summary>
    public async Task EncryptAsync(SecretFolderStatus folder)
    {
        var (files, bytes) = (folder.Encryption!.Waiting, folder.Encryption.WaitingBytes);
        var sure = await dialogs.ShowMessageBoxAsync($"Encrypt {FileSize.Count(files)}?",
            $"{FileSize.Format(bytes)} in {folder.Path}. Each original is deleted once its encrypted copy has been checked. " +
            "Big folders take a while; you can pause any time, and Amy keeps going if you close Amiki. If you have no backup of these files, make one first.",
            yesText: "Encrypt", cancelText: "Cancel", options: Options);
        if (sure == true) await StartAsync(EncryptionWork.Encrypt, files);
    }

    public async Task DecryptAsync(SecretFolderStatus folder)
    {
        var sure = await dialogs.ShowMessageBoxAsync("Turn encryption off?",
            $"All {FileSize.Count(folder.Files)} ({FileSize.Format(folder.Bytes)}) become ordinary files again, which anyone using this PC can open.",
            yesText: "Turn off", cancelText: "Cancel", options: Options);
        if (sure == true) await StartAsync(EncryptionWork.Decrypt, folder.Files);
    }

    private async Task StartAsync(EncryptionWork work, int files)
    {
        if ((await desktop.StartEncryptionAsync(work, files)).Problem is { } problem) snackbar.Add(problem, Severity.Warning);
    }
}
