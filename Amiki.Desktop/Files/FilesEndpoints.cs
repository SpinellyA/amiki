using System.ComponentModel;
using Amiki.Contracts.Desktop;

namespace Amiki.Desktop.Files;

/// <summary>
/// Everything Amy can do with files. There's deliberately no "open this path" or "move that path":
///   GET  /folder               the secret folder and how much is in it
///   PUT  /folder               choose it
///   POST /folder/open          show it in File Explorer
///   POST /folder/open-random   open one of its files
///   GET  /downloads            what's in Downloads
///   POST /downloads/move       move some of it into the secret folder
///   POST /downloads/undo       put the last batch back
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
            if (SecretFolder.PickRandom(folder) is not { } file) return No("Nothing in there opens in a viewer: no pictures, videos, music or documents.");
            try { opener.Open(file.FullName); }
            catch (Win32Exception) { return No($"Windows has no program for {file.Name}."); }
            return Results.Ok(new OpenedFile(file.Name));
        });

        app.MapGet("/downloads", (Downloads downloads) => downloads.List());

        app.MapPost("/downloads/move", (MoveFilesRequest request, SecretFolder secret, FileMover mover) =>
            secret.TryGet(out var folder, out var problem) ? Results.Ok(mover.Move(request.Names, folder)) : No(problem));

        app.MapPost("/downloads/undo", (FileMover mover) => mover.Undo());
    }

    private static IResult No(string problem) => Results.BadRequest(new DesktopProblem(problem));
}
