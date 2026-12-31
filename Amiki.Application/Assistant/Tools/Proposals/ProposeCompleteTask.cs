using Amiki.Application.Data;
using Amiki.Domain.Assistant;
using Amiki.Domain.Tasks;
using Microsoft.EntityFrameworkCore;

namespace Amiki.Application.Assistant.Tools.Proposals;

public sealed class ProposeCompleteTask(IAmikiDb db) : IProposalTool
{
    public ToolDefinition Definition { get; } = ToolDefinition.Create("propose_complete_task",
        "Suggest marking one of the user's open tasks as done. Name it by words from its title.",
        AssistantArea.Tasks,
        """{"type":"object","properties":{"task":{"type":"string","description":"Words from the task's title"}},"required":["task"]}""");

    public async Task<AssistantProposal> ProposeAsync(ToolArguments args, DateTime today, CancellationToken ct)
    {
        var open = await db.Tasks.AsNoTracking().Where(t => t.CompletedAt == null).ToListAsync(ct);
        var task = NamedMatch.Find(args.RequiredText("task", TaskItem.MaxTitle), open, t => t.Title, "open task");
        return new AssistantProposal(Guid.NewGuid(), ProposalKind.CompleteTask, task.Title, TaskId: task.Id);
    }
}
