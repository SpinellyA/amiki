using Amiki.Application.Data;
using Amiki.Domain.Assistant;
using Amiki.Domain.Inbox;
using Microsoft.EntityFrameworkCore;

namespace Amiki.Application.Assistant.Tools.Proposals;

public sealed class ProposeClearInboxNote(IAmikiDb db) : IProposalTool
{
    public ToolDefinition Definition { get; } = ToolDefinition.Create("propose_clear_inbox_note",
        "Suggest removing a note from the Inbox, once it's dealt with. When sorting a note into a task, idea or money, suggest that and this together.",
        AssistantArea.Inbox,
        """{"type":"object","properties":{"note":{"type":"string","description":"Words from the note"}},"required":["note"]}""");

    public async Task<AssistantProposal> ProposeAsync(ToolArguments args, DateTime today, CancellationToken ct)
    {
        var note = NamedMatch.Find(args.RequiredText("note", InboxItem.MaxText), await db.Inbox.AsNoTracking().ToListAsync(ct), n => n.Text, "Inbox note");
        return ProposedChange.Remove(EntityKind.InboxNote, note.Id, $"Remove from Inbox: “{note.Text}”");
    }
}
