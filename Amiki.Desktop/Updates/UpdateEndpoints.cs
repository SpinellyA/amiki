using Amiki.Contracts.Desktop;

namespace Amiki.Desktop.Updates;

/// <summary>
///   GET  /about    which version this is, and how an update is going
///   POST /update   build and install the newest one from the code on this PC
/// </summary>
public static class UpdateEndpoints
{
    public static void MapUpdates(this WebApplication app)
    {
        app.MapGet("/about", (Updater updater) => updater.Info);

        app.MapPost("/update", (Updater updater) =>
            updater.Start() is { } problem ? Results.BadRequest(new DesktopProblem(problem)) : Results.NoContent());
    }
}
