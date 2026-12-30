using Amiki.Contracts.Desktop;

namespace Amiki.Desktop.Encryption;

/// <summary>
/// The secret folder's lock.
///   POST /encryption                turn it on with a password; answers with the recovery key
///   POST /encryption/unlock         with the password
///   POST /encryption/lock           forget the key (stops a run first)
///   PUT  /encryption/password       new password, given the old one or the recovery key
///   POST /encryption/recovery-key   see the recovery key again, given the password
///   POST /encryption/start          encrypt or decrypt everything in the folder
///   POST /encryption/pause
///   GET  /encryption/progress
///   GET  /view/{ticket}             an encrypted file's real contents; needs a ticket, not the code
/// </summary>
public static class EncryptionEndpoints
{
    public const string ViewPath = "/view";

    public static void MapEncryption(this WebApplication app)
    {
        app.MapPost("/encryption", async (PasswordRequest request, Vault vault) => KeyOr(await vault.TurnOnAsync(request.Password)));

        app.MapPost("/encryption/unlock", async (PasswordRequest request, Vault vault) => DoneOr(await vault.UnlockAsync(request.Password)));

        app.MapPost("/encryption/lock", async (Vault vault, EncryptionJob job) =>
        {
            await job.PauseAsync();
            await vault.LockAsync();
            return Results.NoContent();
        });

        app.MapPut("/encryption/password", async (NewPasswordRequest request, Vault vault, EncryptionJob job) =>
            DoneOr(job.Running ? "Pause the encryption first." : await vault.ChangePasswordAsync(request.Proof, request.NewPassword)));

        app.MapPost("/encryption/recovery-key", (PasswordRequest request, Vault vault) => KeyOr(vault.ShowRecoveryKey(request.Password)));

        app.MapPost("/encryption/start", (StartEncryptionRequest request, EncryptionJob job) => DoneOr(job.Start(request.Work, request.Files)));

        app.MapPost("/encryption/pause", async (EncryptionJob job) =>
        {
            await job.PauseAsync();
            return Results.NoContent();
        });

        app.MapGet("/encryption/progress", (EncryptionJob job) => job.Progress is { } progress ? Results.Ok(progress) : Results.NoContent());

        app.MapGet(ViewPath + "/{ticket}", (string ticket, Vault vault, ViewTickets tickets, HttpResponse response) =>
        {
            if (tickets.PathOf(ticket) is not { } path || !vault.TryGet(out var open, out _)
                || BrowserFormats.ContentTypeOf(path) is not { } type || open.Read(path, vault.Touch) is not { } file) return Results.NotFound();
            response.Headers.XContentTypeOptions = "nosniff";
            return Results.Stream(file, type, enableRangeProcessing: true);
        });
    }

    private static IResult DoneOr(string? problem) => problem is null ? Results.NoContent() : Results.BadRequest(new DesktopProblem(problem));

    private static IResult KeyOr((string? RecoveryKey, string? Problem) answer) =>
        answer.RecoveryKey is { } key ? Results.Ok(new RecoveryKeyReply(key)) : Results.BadRequest(new DesktopProblem(answer.Problem!));
}
