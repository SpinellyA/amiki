using Amiki.Application.Data;
using Amiki.Domain.Assistant;
using Amiki.Domain.Clock;
using Microsoft.EntityFrameworkCore;

namespace Amiki.Application.Assistant.Tools.Proposals;

public sealed class ProposeMoveTime(IAmikiDb db) : IProposalTool
{
    public ToolDefinition Definition { get; } = ToolDefinition.Create("propose_move_time",
        "Suggest moving, resizing or removing a time block already on the user's Clock.",
        AssistantArea.Tasks, """
        {"type":"object","properties":{
          "date":{"type":"string","description":"The day it's on now, yyyy-MM-dd; omit for today"},
          "block":{"type":"string","description":"Words from what it's for; add its start like 'Gym, 9:00 AM' if there are several"},
          "remove":{"type":"boolean","description":"True to take it off the Clock"},
          "new_date":{"type":"string","description":"yyyy-MM-dd, if the day changes"},
          "start":{"type":"string","description":"New 24-hour start; the length stays unless 'end' is given too"},
          "end":{"type":"string","description":"New 24-hour end"}},
         "required":["block"]}
        """);

    public async Task<AssistantProposal> ProposeAsync(ToolArguments args, DateTime today, CancellationToken ct)
    {
        var day = args.Date("date") ?? today;
        var blocks = await db.TimeBlocks.AsNoTracking().Where(b => b.Day == day).ToListAsync(ct);
        var before = NamedMatch.Find(args.RequiredText("block", TimeBlock.MaxLabel), blocks, BlockText.Of, $"time block on {day:MMM d}");
        if (args.Flag("remove")) return ProposedChange.Remove(EntityKind.TimeBlock, before.Id, $"Take {BlockText.Of(before)} off {day:ddd, MMM d}");

        var after = before.Clone();
        after.Day = args.Date("new_date") ?? before.Day;
        after.StartMinute = args.Minute("start") ?? before.StartMinute;
        after.EndMinute = args.Minute("end") ?? after.StartMinute + before.Minutes;
        var there = after.Day == day ? blocks : await db.TimeBlocks.AsNoTracking().Where(b => b.Day == after.Day).ToListAsync(ct);
        if (new DayPlan(after.Day, there).ClashWith(after) is { } clash) throw new ToolException($"That overlaps {BlockText.Of(clash)}. Pick another time.");
        return ProposedChange.Edit(EntityKind.TimeBlock, before, after, $"Move {BlockText.Of(before)} → {after.Day:ddd, MMM d}, {after.Starts:h:mm tt} to {after.Ends:h:mm tt}");
    }
}
