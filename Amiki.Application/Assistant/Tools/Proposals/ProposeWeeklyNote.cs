using Amiki.Application.Data;
using Amiki.Domain;
using Amiki.Domain.Assistant;
using Amiki.Domain.Review;
using Microsoft.EntityFrameworkCore;

namespace Amiki.Application.Assistant.Tools.Proposals;

public sealed class ProposeWeeklyNote(IAmikiDb db) : IProposalTool
{
    public ToolDefinition Definition { get; } = ToolDefinition.Create("propose_weekly_note",
        "Suggest adding to the user's weekly review, in their words: what went well, what to change. Added below what's already written.",
        AssistantArea.WeeklyNotes, """
        {"type":"object","properties":{
          "week":{"type":"string","enum":["this","last"]},
          "went_well":{"type":"string"},
          "to_change":{"type":"string"}}}
        """);

    public async Task<AssistantProposal> ProposeAsync(ToolArguments args, DateTime today, CancellationToken ct)
    {
        var (well, change) = (args.Text("went_well"), args.Text("to_change"));
        if (well is null && change is null) throw new ToolException("Give 'went_well', 'to_change' or both.");
        var week = args.Text("week") == "last" ? WeekRange.Of(today).Previous : WeekRange.Of(today);
        var before = await db.WeeklyNotes.AsNoTracking().FirstOrDefaultAsync(n => n.WeekStart == week.Start, ct);

        var after = before?.Clone() ?? WeeklyNote.For(week.Start);
        after.WentWell = Below(after.WentWell, well);
        after.ToChange = Below(after.ToChange, change);
        var says = $"Add to the review of {week.Label}: " + string.Join(" · ", new[] { well is null ? null : $"went well “{well}”", change is null ? null : $"to change “{change}”" }.OfType<string>());
        return before is null ? ProposedChange.Add(EntityKind.WeeklyNote, after, says) : ProposedChange.Edit(EntityKind.WeeklyNote, before, after, says);
    }

    private static string Below(string written, string? added) =>
        added is null ? written : string.IsNullOrWhiteSpace(written) ? added : $"{written.TrimEnd()}\n{added}";
}
