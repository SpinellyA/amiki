using Amiki.Application.Data;
using Amiki.Domain.Assistant;
using Amiki.Domain.Clock;
using Microsoft.EntityFrameworkCore;

namespace Amiki.Application.Assistant.Tools.Proposals;

/// <summary>Several blocks go on one card, so a whole day can be planned with one tap.</summary>
public sealed class ProposePlanTime(IAmikiDb db) : IProposalTool
{
    private const int MaxBlocks = 20;

    public ToolDefinition Definition { get; } = ToolDefinition.Create("propose_plan_time",
        "Suggest blocking out time on the user's Clock, one block or a whole day at once. Check day_schedule first: blocks can't overlap ones already there. At least 15 minutes each, in 5-minute steps.",
        AssistantArea.Tasks, """
        {"type":"object","properties":{
          "date":{"type":"string","description":"yyyy-MM-dd; omit for today"},
          "blocks":{"type":"array","items":{"type":"object","properties":{
            "for":{"type":"string","description":"A task's exact title, or a short label like 'Lunch'"},
            "start":{"type":"string","description":"24-hour time like 14:00"},
            "end":{"type":"string","description":"24-hour time like 15:30"}},
           "required":["for","start","end"]}}},
         "required":["blocks"]}
        """);

    public async Task<AssistantProposal> ProposeAsync(ToolArguments args, DateTime today, CancellationToken ct)
    {
        var day = args.Date("date") ?? today;
        var wanted = args.Items("blocks");
        if (wanted.Count is 0 or > MaxBlocks) throw new ToolException($"Give 1 to {MaxBlocks} blocks.");

        var taken = await db.TimeBlocks.AsNoTracking().Where(b => b.Day == day).ToListAsync(ct);
        var tasks = await db.Tasks.AsNoTracking().Where(t => t.CompletedAt == null).ToListAsync(ct);
        var blocks = new List<TimeBlock>();
        foreach (var item in wanted)
        {
            var label = item.RequiredText("for", TimeBlock.MaxLabel);
            var task = tasks.FirstOrDefault(t => string.Equals(t.Title, label, StringComparison.OrdinalIgnoreCase));
            var block = new TimeBlock
            {
                Day = day, Label = task?.Title ?? label, TaskId = task?.Id,
                StartMinute = item.Minute("start") ?? throw new ToolException("Every block needs a 'start'."),
                EndMinute = item.Minute("end") ?? throw new ToolException("Every block needs an 'end'."),
            };
            if (new DayPlan(day, [.. taken, .. blocks]).ClashWith(block) is { } clash)
                throw new ToolException($"{BlockText.Of(block)} overlaps {BlockText.Of(clash)}. Pick another time.");
            blocks.Add(block);
        }
        return ProposedChange.Card($"Plan {day:ddd, MMM d}: {string.Join(" · ", blocks.OrderBy(b => b.StartMinute).Select(BlockText.Of))}",
            [.. blocks.Select(b => ProposedChange.Added(EntityKind.TimeBlock, b))]);
    }
}
