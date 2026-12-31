using Amiki.Application.Data;
using Amiki.Domain.Assistant;
using Amiki.Domain.Grades;
using Microsoft.EntityFrameworkCore;

namespace Amiki.Application.Assistant.Tools.Proposals;

/// <summary>A whole semester's grades go on one card. A subject that's already listed gets its grade filled in instead of a double.</summary>
public sealed class ProposeAddGrades(IAmikiDb db) : IProposalTool
{
    private const int MaxSubjects = 20;

    public ToolDefinition Definition { get; } = ToolDefinition.Create("propose_add_grades",
        "Suggest adding subjects with their grades to one semester, or correcting ones already there. Put all of them in one call. Leave the grade out for subjects still being taken or an INC. Grades are 1.00 to 3.00 in steps of 0.25, 4.00 or 5.00.",
        AssistantArea.Grades, """
        {"type":"object","properties":{
          "school_year":{"type":"integer","description":"The year it starts, 2026 for 2026-27; omit school_year and term for the current semester"},
          "term":{"type":"string","enum":["first","second","midyear"]},
          "subjects":{"type":"array","items":{"type":"object","properties":{
            "name":{"type":"string","description":"Like 'Math 21'"},
            "units":{"type":"number","description":"Ask if they didn't say; not needed for a subject already listed"},
            "grade":{"type":"number"},
            "counts_toward_honors":{"type":"boolean","description":"Omit unless they said; PE and NSTP are left out by themselves"}},
           "required":["name"]}}},
         "required":["subjects"]}
        """);

    public async Task<AssistantProposal> ProposeAsync(ToolArguments args, DateTime today, CancellationToken ct)
    {
        var given = args.Items("subjects");
        if (given.Count is 0 or > MaxSubjects) throw new ToolException($"Give 1 to {MaxSubjects} subjects.");
        var semester = args.Semester("school_year", "term") ?? Semester.On(today);
        var listed = await db.Subjects.AsNoTracking().Where(s => s.Semester == semester).ToListAsync(ct);

        var changes = new List<EntityChange>();
        var says = new List<string>();
        foreach (var item in given)
        {
            var name = item.RequiredText("name", Subject.MaxName);
            var before = listed.FirstOrDefault(s => string.Equals(s.Name, name, StringComparison.OrdinalIgnoreCase));
            var after = before?.Clone() ?? new Subject { Name = name, Semester = semester, Counts = Subject.UsuallyCounts(name) };
            if (item.Amount("units") is { } units) after.Units = units;
            else if (before is null) throw new ToolException($"How many units is {name}? Ask the user.");
            if (item.Amount("grade") is { } grade) after.Grade = grade;
            if (item.Has("counts_toward_honors")) after.Counts = item.Flag("counts_toward_honors");

            changes.Add(before is null ? ProposedChange.Added(EntityKind.Subject, after) : ProposedChange.Edited(EntityKind.Subject, before, after));
            says.Add($"{after.Name} ({after.Units:0.##}u) {(after.Grade is { } g ? $"{g:0.00}" : "no grade yet")}{(after.Counts ? "" : ", not counted")}");
        }
        return ProposedChange.Card($"Save for {semester.Name}: {string.Join(" · ", says)}", changes);
    }
}
