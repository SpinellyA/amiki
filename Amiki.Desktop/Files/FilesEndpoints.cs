using System.ComponentModel;
using Amiki.Contracts.Desktop;
using Amiki.Desktop.Encryption;
using Amiki.Desktop.Tags;

namespace Amiki.Desktop.Files;

/// <summary>
/// Everything Amy can do with files. {place} is "secret" or "downloads"; nowhere else exists to her.
///   GET  /folder                    the secret folder and how much is in it
///   PUT  /folder                    choose it
///   POST /folder/open               show it in File Explorer
///   POST /folder/open-random        open one of its files
///   GET  /files/{place}?path=       what's in one of its folders
///   GET  /files/{place}/thumbnail?path=
///   POST /files/{place}/open        open a file (see OpenedAs for the ways that can go)
///   POST /files/secret/take-out     move files from the secret folder to Downloads
///   POST /downloads/move            move files into the secret folder
///   POST /downloads/undo            put the last batch back
/// </summary>
public static class FilesEndpoints
{
    public static void MapFiles(this WebApplication app)
    {
        app.MapGet("/folder", (Vault vault) => vault.Status());

        app.MapPut("/folder", async (SetFolderRequest request, SecretFolder secret, Vault vault, EncryptionJob job) =>
        {
            if (job.Running) return No("Pause the encryption first.");
            if (secret.Choose(request.Path) is { } problem) return No(problem);
            await vault.LockAsync();
            return Results.Ok(vault.Status());
        });

        app.MapPost("/folder/open", (SecretFolder secret, IFileOpener opener) =>
        {
            if (!secret.TryGet(out var folder, out var problem)) return No(problem);
            opener.Open(folder);
            return Results.NoContent();
        });

        app.MapPost("/folder/open-random", async (Places places, CancellationToken ct) =>
        {
            if (!places.TryGet(FilePlace.Secret, out var files, out var problem)) return No(problem);
            return files.PickRandom() is { } path
                ? await OpenAsync(files, path, inWindows: false, ct)
                : No("Nothing in there opens in a viewer: no pictures, videos, music or documents.");
        });

        app.MapGet("/files/{place}", async (FilePlace place, string? path, Places places, FolderTags tags) =>
        {
            if (!places.TryGet(place, out var files, out var problem)) return No(problem);
            if (files.List(path) is not { } entries) return No("That folder isn't there any more.");
            // Files are still listed when their tags can't be read.
            return place == FilePlace.Secret && (await tags.ReadAsync()).Book is { } book
                ? Results.Ok(entries.Select(e => e.IsFolder ? e : e with { Marks = book.Of(e.Path) }))
                : Results.Ok(entries);
        });

        app.MapGet("/files/{place}/thumbnail", async (FilePlace place, string path, Places places, CancellationToken ct) =>
            places.TryGet(place, out var files, out _) && await files.ThumbnailAsync(path, ct) is { } jpeg
                ? Results.Bytes(jpeg, "image/jpeg")
                : Results.NotFound());

        app.MapPost("/files/{place}/open", async (FilePlace place, OpenFileRequest request, Places places, CancellationToken ct) =>
            places.TryGet(place, out var files, out var problem) ? await OpenAsync(files, request.Path, request.InWindows, ct) : No(problem));

        app.MapPost("/files/secret/take-out", async (MoveFilesRequest request, Places places, FileMover mover) =>
            !places.TryGet(FilePlace.Downloads, out _, out var problem) || !places.TryGet(FilePlace.Secret, out var secret, out problem)
                ? No(problem)
                : Results.Ok(await mover.TakeOutAsync(request.Paths, secret)));

        app.MapPost("/downloads/move", async (MoveFilesRequest request, Places places, FileMover mover) =>
            !places.TryGet(FilePlace.Downloads, out _, out var problem) || !places.TryGet(FilePlace.Secret, out var secret, out problem)
                ? No(problem)
                : Results.Ok(await mover.MoveInAsync(request.Paths, secret)));

        app.MapPost("/downloads/undo", async (Places places, FileMover mover) =>
            places.TryGet(FilePlace.Secret, out var secret, out var problem) ? Results.Ok(await mover.UndoAsync(secret)) : No(problem));
    }

    private static async Task<IResult> OpenAsync(IFolderFiles files, string path, bool inWindows, CancellationToken ct)
    {
        try { return await files.OpenAsync(path, inWindows, ct) is { } opened ? Results.Ok(opened) : No("That file isn't there any more."); }
        catch (Win32Exception) { return No($"Windows has no program for {path.Split('/')[^1]}."); }
        catch (Exception ex) when (ex is IOException or InvalidDataException) { return No(ex.Message); }
    }

    private static IResult No(string problem) => Results.BadRequest(new DesktopProblem(problem));
}
