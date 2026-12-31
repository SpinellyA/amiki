using Amiki.Application.Data;
using Amiki.Domain;
using Amiki.Domain.Assistant;
using Amiki.Domain.Tasks;
using Microsoft.EntityFrameworkCore;

namespace Amiki.Application.Assistant.Tools.Proposals;

public sealed class ProposeEditTask(IAmikiDb db) : IProposalTool
{
    public ToolDefinition Definition { get; } = ToolDefinition.Create("propose_edit_task",
        "Suggest changing an open task: move its due date, rename it, set its priority, project or notes. Give only what changes.",
        AssistantArea.Tasks, """
        {"type":"object","properties":{
          "task":{"type":"string","description":"Words from the task's title"},
          "title":{"type":"string","description":"A new title"},
          "due":{"type":"string","description":"yyyy-MM-dd"},
          "no_due_date":{"type":"boolean","description":"True to take the due date off"},
          "project":{"type":"string","description":"A project tag without #"},
          "priority":{"type":"string","enum":["none","low","medium","high"]},
          "notes":{"type":"string","description":"Replaces the notes; include the old ones to keep them"}},
         "required":["task"]}
        """);

    public async Task<AssistantProposal> ProposeAsync(ToolArguments args, DateTime today, CancellationToken ct)
    {
        var open = await db.Tasks.AsNoTracking().Where(t => t.CompletedAt == null).ToListAsync(ct);
        var before = NamedMatch.Find(args.RequiredText("task", TaskItem.MaxTitle), open, t => t.Title, "open task");

        var after = before.Clone();
        after.Title = args.Text("title") ?? before.Title;
        after.Due = args.Flag("no_due_date") ? null : args.Date("due") ?? before.Due;
        after.Project = Tags.Clean(args.Text("project")) ?? before.Project;
        after.Priority = Enum.TryParse<Priority>(args.Text("priority"), ignoreCase: true, out var priority) ? priority : before.Priority;
        after.Notes = args.Text("notes") ?? before.Notes;

        var says = new List<string>();
        if (after.Title != before.Title) says.Add($"rename to “{after.Title}”");
        if (after.Due != before.Due) says.Add(after.Due is { } due ? $"due {due:ddd, MMM d}" : "no due date");
        if (after.Project != before.Project) says.Add($"#{after.Project}");
        if (after.Priority != before.Priority) says.Add(after.Priority == Priority.None ? "no priority" : $"{after.Priority.ToString().ToLowerInvariant()} priority");
        if (after.Notes != before.Notes) says.Add("new notes");
        return ProposedChange.Edit(EntityKind.Task, before, after, $"Change “{before.Title}”: {string.Join(" · ", says)}");
    }
}
