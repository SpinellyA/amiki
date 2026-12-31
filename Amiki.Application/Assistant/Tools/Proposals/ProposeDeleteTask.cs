using Amiki.Application.Data;
using Amiki.Domain.Assistant;
using Amiki.Domain.Tasks;
using Microsoft.EntityFrameworkCore;

namespace Amiki.Application.Assistant.Tools.Proposals;

public sealed class ProposeDeleteTask(IAmikiDb db) : IProposalTool
{
    public ToolDefinition Definition { get; } = ToolDefinition.Create("propose_delete_task",
        "Suggest deleting an open task the user doesn't want any more. When they did it, use propose_complete_task instead.",
        AssistantArea.Tasks,
        """{"type":"object","properties":{"task":{"type":"string","description":"Words from the task's title"}},"required":["task"]}""");

    public async Task<AssistantProposal> ProposeAsync(ToolArguments args, DateTime today, CancellationToken ct)
    {
        var open = await db.Tasks.AsNoTracking().Where(t => t.CompletedAt == null).ToListAsync(ct);
        var task = NamedMatch.Find(args.RequiredText("task", TaskItem.MaxTitle), open, t => t.Title, "open task");
        return ProposedChange.Remove(EntityKind.Task, task.Id, $"Delete the task “{task.Title}”");
    }
}
