using Amiki.Application.Data;
using Amiki.Domain.Assistant;
using Amiki.Domain.Grades;
using Microsoft.EntityFrameworkCore;

namespace Amiki.Application.Assistant.Tools.Proposals;

public sealed class ProposeSetGradeGoal(IAmikiDb db) : IProposalTool
{
    public ToolDefinition Definition { get; } = ToolDefinition.Create("propose_set_grade_goal",
        "Suggest setting or changing the grade goal, which is what makes 'what do I need' work. Needs the honor, the units in the whole course that count (without PE and NSTP) and how many semesters come after this one. If they'd rather not list old subjects, include the average they already have and its units. Give only what they said; the rest stays as it is.",
        AssistantArea.Grades, """
        {"type":"object","properties":{
          "honor":{"type":"string","enum":["summa","magna","cum_laude"]},
          "course_units":{"type":"number"},
          "semesters_after_this_one":{"type":"integer","description":"Full semesters still to come after the current one; 0 if this is the last. Midyears don't count"},
          "average_so_far":{"type":"number","description":"Like 1.5123"},
          "units_so_far":{"type":"number","description":"Units inside that average"},
          "average_includes_current_semester":{"type":"boolean","description":"Whether this semester's grades are already in that average; ask if unclear"}}}
        """);

    public async Task<AssistantProposal> ProposeAsync(ToolArguments args, DateTime today, CancellationToken ct)
    {
        var before = await db.GradeGoals.AsNoTracking().FirstOrDefaultAsync(ct);
        var after = before?.Clone() ?? new GradeGoal();
        after.Target = args.Text("honor") switch { "summa" => Honors.Summa, "magna" => Honors.Magna, "cum_laude" => Honors.CumLaude, _ => after.Target };
        after.TotalUnits = args.Amount("course_units") ?? after.TotalUnits;
        if (after.TotalUnits == 0) throw new ToolException("Ask how many units their whole course has (without PE and NSTP).");
        if (args.Has("average_so_far") || args.Has("units_so_far"))
        {
            after.EarlierAverage = args.Amount("average_so_far") ?? after.EarlierAverage;
            after.EarlierUnits = args.Amount("units_so_far") ?? after.EarlierUnits;
            if (!args.Has("average_includes_current_semester")) throw new ToolException("Ask whether that average already includes this semester's grades.");
            after.EarlierThrough = args.Flag("average_includes_current_semester") ? Semester.On(today) : Semester.On(today).Previous;
        }
        if (args.Number("semesters_after_this_one") is { } left)
            after.LastSemester = left is >= 0 and <= 12 ? Semester.On(today).FullSemestersLater(left) : throw new ToolException("'semesters_after_this_one' has to be 0 to 12.");
        else if (before is null) throw new ToolException("Ask how many semesters they have left after this one.");

        var says = $"Set the grade goal: {after.Target.Name()} ({after.Target.Cutoff()}) · {after.TotalUnits:0.##} units in the course · until {after.LastSemester.Name}"
            + (after.HasEarlier ? $" · starting from {after.EarlierAverage} over {after.EarlierUnits:0.##} units, through {after.EarlierThrough!.Value.Name}" : "");
        return before is null ? ProposedChange.Add(EntityKind.GradeGoal, after, says) : ProposedChange.Edit(EntityKind.GradeGoal, before, after, says);
    }
}
