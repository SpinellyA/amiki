using Amiki.Application.Data;
using Amiki.Domain;
using Amiki.Domain.Assistant;
using Amiki.Domain.Ideas;
using Microsoft.EntityFrameworkCore;

namespace Amiki.Application.Assistant.Tools.Proposals;

public sealed class ProposeEditIdea(IAmikiDb db) : IProposalTool
{
    private const int ShownText = 60;

    public ToolDefinition Definition { get; } = ToolDefinition.Create("propose_edit_idea",
        "Suggest changing an idea: move it to parked, in progress or done, rewrite it, or add tags.",
        AssistantArea.Ideas, """
        {"type":"object","properties":{
          "idea":{"type":"string","description":"Words from the idea"},
          "status":{"type":"string","enum":["parked","in_progress","done"]},
          "text":{"type":"string","description":"Replaces the whole text"},
          "add_tags":{"type":"array","items":{"type":"string"},"description":"Tags without #"}},
         "required":["idea"]}
        """);

    public async Task<AssistantProposal> ProposeAsync(ToolArguments args, DateTime today, CancellationToken ct)
    {
        var ideas = await db.Ideas.AsNoTracking().Where(i => i.ArchivedAt == null).ToListAsync(ct);
        var before = NamedMatch.Find(args.RequiredText("idea", Idea.MaxText), ideas, i => i.Text, "idea");
        IdeaStatus? status = args.Text("status") switch
        {
            "parked" => IdeaStatus.Parked,
            "in_progress" => IdeaStatus.InProgress,
            "done" => IdeaStatus.Done,
            _ => null,
        };

        var after = before.WithStatus(status ?? before.Status, today);
        after.Text = args.Text("text") ?? before.Text;
        var newTags = args.TextList("add_tags").Select(Tags.Clean).OfType<string>().Except(before.Tags).ToList();
        after.Tags = [.. before.Tags, .. newTags];

        var says = new List<string>();
        if (after.Status != before.Status) says.Add($"move to {(after.Status == IdeaStatus.InProgress ? "in progress" : after.Status.ToString().ToLowerInvariant())}");
        if (after.Text != before.Text) says.Add($"rewrite as “{after.Text}”");
        says.AddRange(newTags.Select(t => "#" + t));
        var name = before.Text.Length > ShownText ? before.Text[..ShownText] + "…" : before.Text;
        return ProposedChange.Edit(EntityKind.Idea, before, after, $"Change the idea “{name}”: {string.Join(" · ", says)}");
    }
}
