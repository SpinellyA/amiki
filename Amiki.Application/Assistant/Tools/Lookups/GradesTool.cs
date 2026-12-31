using System.Text.Json.Nodes;
using Amiki.Application.Data;
using Amiki.Domain.Assistant;
using Amiki.Domain.Grades;
using Microsoft.EntityFrameworkCore;

namespace Amiki.Application.Assistant.Tools.Lookups;

public sealed class GradesTool(IAmikiDb db) : ILookupTool
{
    public ToolDefinition Definition { get; } = ToolDefinition.Create("grades",
        "The user's university grades (UP scale: 1.00 is best, 3.00 the lowest pass, 5.00 fails; LOWER is better): average so far, goal, the average everything left needs for each honor, what next semester does to that, and every subject. Use for GWA, honors, 'what do I need', or how a subject went. The numbers are already worked out; don't recalculate them.",
        AssistantArea.Grades);

    public async Task<JsonNode> RunAsync(ToolArguments args, DateTime today, CancellationToken ct)
    {
        var subjects = await db.Subjects.AsNoTracking().ToListAsync(ct);
        var goal = await db.GradeGoals.AsNoTracking().FirstOrDefaultAsync(ct);
        var outlook = new GradeOutlook(subjects, goal, today);

        var result = ToolResult.Rows(subjects.OrderByDescending(s => s.Semester.Code).ThenBy(s => s.Name).Select(s => new JsonObject
        {
            ["semester"] = s.Semester.Name,
            ["subject"] = s.Name,
            ["units"] = s.Units,
            ["grade"] = s.Grade,
            ["counts_toward_honors"] = s.Counts,
        }));
        // Never rounded in their favor: the cutoffs are absolute.
        result["average_so_far"] = outlook.Average is { } average ? Math.Ceiling(average * 10000) / 10000 : null;
        result["units_so_far"] = outlook.Units;
        if (goal is null)
        {
            result["goal"] = "Not set. Needed to work out what's required: propose_set_grade_goal.";
            return result;
        }
        result["goal"] = $"{goal.Target.Name()} ({goal.Target.Cutoff()})";
        result["starting_average_included"] = goal.HasEarlier ? $"{goal.EarlierAverage} over {goal.EarlierUnits} units, through {goal.EarlierThrough!.Value.Name}" : null;
        result["units_left"] = outlook.UnitsLeft;
        result["semesters_left"] = outlook.SemestersLeft;
        result["needed_average_in_everything_left"] = new JsonObject(Enum.GetValues<Honors>()
            .Select(h => KeyValuePair.Create(h.Name(), (JsonNode?)Need(outlook.NeedFor(h), outlook.ReachOf(h)))));
        if (outlook.NeedFor(goal.Target)?.Mix() is { } mix)
            result["one_way_to_get_there"] = $"{mix.Better} in most subjects, with at most {mix.LowerUnits} of the {outlook.UnitsLeft} units at {mix.Lower}";
        result["if_next_semester_averages"] = new JsonObject(outlook.NextSemesterCases(goal.Target)
            .Select(c => KeyValuePair.Create($"{c.Average}", (JsonNode?)$"the semesters after it need {Need(c.After, c.After.Reach)}")));
        result["next_semester_units"] = outlook.NextUnits;
        return result;
    }

    private static string Need(GradeNeed? need, Reach reach) => reach switch
    {
        Reach.Gone => "out of reach",
        Reach.Safe => need is null ? "already made it" : "just pass everything",
        _ => $"{Math.Floor(need!.Average * 100) / 100} or better",
    };
}
