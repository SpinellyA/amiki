using Amiki.Contracts.Desktop;

namespace Amiki.Desktop.Activity;

/// <summary>
/// Which apps and sites your time went to.
///   GET  /activity?from=&amp;to=   the days from and to, both included
///   GET  /activity/summary     the last month by name, without page titles, for Amiki's chat
///   PUT  /activity/on          start or pause counting
///   PUT  /activity/kind        what an app or site is
///   PUT  /activity/rule        what pages with certain words in the title are
///   PUT  /activity/never       never record something, or record it again
///   POST /activity/delete      delete everything recorded; how things are sorted stays
/// </summary>
public static class ActivityEndpoints
{
    public static void MapActivity(this WebApplication app)
    {
        app.MapGet("/activity", (DateOnly from, DateOnly to, ActivityRecorder recorder, ActivityReports reports) =>
        {
            if (to < from || to.DayNumber - from.DayNumber > ActivityReport.KeepDays) return No("Pick fewer days.");
            recorder.Save();
            return Results.Ok(reports.Between(from, to));
        });

        app.MapGet("/activity/summary", (ActivityRecorder recorder, ActivityReports reports, TimeProvider clock) =>
        {
            recorder.Save();
            return reports.Summary(DateOnly.FromDateTime(clock.GetLocalNow().DateTime));
        });

        app.MapPut("/activity/on", (SetActivityRequest request, ActivityChoicesFile choices, HistoryImport import) =>
        {
            if (request.On) import.Run();
            choices.Change(c => c with { On = request.On });
            return Results.NoContent();
        });

        app.MapPut("/activity/kind", (SortActivityRequest request, ActivityChoicesFile choices) =>
        {
            if (!Enum.IsDefined(request.Kind)) return No("That isn't a kind.");
            choices.Change(c => c.Sort(request.Key, request.Kind));
            return Results.NoContent();
        });

        app.MapPut("/activity/rule", (PageRule rule, ActivityChoicesFile choices) =>
        {
            var words = rule.Words.Trim();
            if (words.Length == 0) return No("Type a word from the title first.");
            if (!Enum.IsDefined(rule.Kind)) return No("That isn't a kind.");
            choices.Change(c => c.Sort(rule with { Words = words }));
            return Results.NoContent();
        });

        app.MapPut("/activity/never", (NeverRecordRequest request, ActivityChoicesFile choices, ActivityRecorder recorder, ActivityLog log) =>
        {
            choices.Change(c => c.Record(new(request.Key, request.Name), request.Never));
            if (request.Never)
            {
                // Saving drops its unsaved time, now that it isn't recorded any more.
                recorder.Save();
                log.Forget(request.Key);
            }
            return Results.NoContent();
        });

        app.MapPost("/activity/delete", (ActivityRecorder recorder, ActivityLog log) =>
        {
            recorder.Forget();
            log.DeleteAll();
            return Results.NoContent();
        });
    }

    private static IResult No(string problem) => Results.BadRequest(new DesktopProblem(problem));
}
