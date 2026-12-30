using System.ComponentModel;
using Amiki.Contracts.Desktop;
using Amiki.Desktop.Thumbnails;

namespace Amiki.Desktop.Files;

/// <summary>
/// Everything Amy can do with files. {place} is "secret" or "downloads"; nowhere else exists to her.
///   GET  /folder                    the secret folder and how much is in it
///   PUT  /folder                    choose it
///   POST /folder/open               show it in File Explorer
///   POST /folder/open-random        open one of its files
///   GET  /files/{place}?path=       what's in one of its folders
///   GET  /files/{place}/thumbnail?path=
///   POST /files/{place}/open        open a file, or show it in its folder when it isn't something to look at
///   POST /downloads/move            move files into the secret folder
///   POST /downloads/undo            put the last batch back
/// </summary>
public static class FilesEndpoints
{
    public static void MapFiles(this WebApplication app)
    {
        app.MapGet("/folder", (SecretFolder secret) => secret.Status());

        app.MapPut("/folder", (SetFolderRequest request, SecretFolder secret) =>
            secret.Choose(request.Path) is { } problem ? No(problem) : Results.Ok(secret.Status()));

        app.MapPost("/folder/open", (SecretFolder secret, IFileOpener opener) =>
        {
            if (!secret.TryGet(out var folder, out var problem)) return No(problem);
            opener.Open(folder);
            return Results.NoContent();
        });

        app.MapPost("/folder/open-random", (SecretFolder secret, IFileOpener opener) =>
        {
            if (!secret.TryGet(out var folder, out var problem)) return No(problem);
            return SecretFolder.PickRandom(folder) is { } file
                ? Open(file, opener)
                : No("Nothing in there opens in a viewer: no pictures, videos, music or documents.");
        });

        app.MapGet("/files/{place}", (FilePlace place, string? path, FileBrowser browser) =>
        {
            if (!browser.TryGetTop(place, out var top, out var problem)) return No(problem);
            return FileBrowser.List(top, path) is { } entries ? Results.Ok(entries) : No("That folder isn't there any more.");
        });

        app.MapGet("/files/{place}/thumbnail", async (FilePlace place, string path, FileBrowser browser, IThumbnailMaker thumbnails, CancellationToken ct) =>
            browser.TryGetTop(place, out var top, out _)
            && FileBrowser.Find(top, path) is FileInfo file
            && FolderEntry.KindOf(file.Name) != FileKind.Other
            && await thumbnails.MakeAsync(file.FullName, ct) is { } jpeg
                ? Results.Bytes(jpeg, "image/jpeg")
                : Results.NotFound());

        app.MapPost("/files/{place}/open", (FilePlace place, OpenFileRequest request, FileBrowser browser, IFileOpener opener) =>
        {
            if (!browser.TryGetTop(place, out var top, out var problem)) return No(problem);
            return FileBrowser.Find(top, request.Path) is FileInfo file ? Open(file, opener) : No("That file isn't there any more.");
        });

        app.MapPost("/downloads/move", (MoveFilesRequest request, FileBrowser browser, FileMover mover) =>
        {
            if (!browser.TryGetTop(FilePlace.Secret, out var folder, out var problem)) return No(problem);
            if (!browser.TryGetTop(FilePlace.Downloads, out var downloads, out problem)) return No(problem);
            return Results.Ok(mover.Move(request.Paths, downloads, folder));
        });

        app.MapPost("/downloads/undo", (FileMover mover) => mover.Undo());
    }

    // Programs, scripts and the like are only shown in their folder: Amy never runs anything.
    private static IResult Open(FileInfo file, IFileOpener opener)
    {
        if (FolderEntry.KindOf(file.Name) == FileKind.Other)
        {
            opener.Show(file.FullName);
            return Results.Ok(new OpenedFile(file.Name, OnlyShown: true));
        }
        try { opener.Open(file.FullName); }
        catch (Win32Exception) { return No($"Windows has no program for {file.Name}."); }
        return Results.Ok(new OpenedFile(file.Name));
    }

    private static IResult No(string problem) => Results.BadRequest(new DesktopProblem(problem));
}
