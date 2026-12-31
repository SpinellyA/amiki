using Amiki.Application.Data;
using Amiki.Domain.Assistant;
using Amiki.Domain.Finance;
using Amiki.Domain.Wishlist;
using Microsoft.EntityFrameworkCore;

namespace Amiki.Application.Assistant.Tools.Proposals;

public sealed class ProposeEditWish(IAmikiDb db) : IProposalTool
{
    public ToolDefinition Definition { get; } = ToolDefinition.Create("propose_edit_wish",
        "Suggest changing a wishlist item: its price, name, note or the date they want it by, or moving it to want, saving or skipped (move it on its own card). When they've bought it, tell them to tap 'Bought it' on the Wishlist page, which logs the money too.",
        AssistantArea.Money, """
        {"type":"object","properties":{
          "item":{"type":"string","description":"Words from its name"},
          "move_to":{"type":"string","enum":["want","saving","skipped"]},
          "price":{"type":"number"},
          "name":{"type":"string"},
          "note":{"type":"string"},
          "wanted_by":{"type":"string","description":"yyyy-MM-dd"}},
         "required":["item"]}
        """);

    public async Task<AssistantProposal> ProposeAsync(ToolArguments args, DateTime today, CancellationToken ct)
    {
        var before = NamedMatch.Find(args.RequiredText("item", WishItem.MaxName), await db.Wishlist.AsNoTracking().Where(w => w.Status != WishStatus.Bought).ToListAsync(ct), w => w.Name, "wishlist item");
        if (args.Text("move_to") is { } to)
        {
            if (!Enum.TryParse<WishStatus>(to, ignoreCase: true, out var status) || status == WishStatus.Bought) throw new ToolException("'move_to' is want, saving or skipped.");
            return status == before.Status ? throw new ToolException("It's already there.")
                : new AssistantProposal(Guid.NewGuid(), ProposalKind.MoveWish, before.Name, WishId: before.Id, WishStatus: status);
        }

        var after = args.Amount("price") is { } price ? before.Repriced(Math.Round(price, 2), today) : before.Clone();
        after.Name = args.Text("name") ?? before.Name;
        after.Note = args.Text("note") ?? before.Note;
        after.TargetDate = args.Date("wanted_by") ?? before.TargetDate;

        var says = new List<string>();
        if (after.Name != before.Name) says.Add($"rename to “{after.Name}”");
        if (after.Price != before.Price) says.Add($"{Money.Format(before.Price)} → {Money.Format(after.Price)}");
        if (after.TargetDate != before.TargetDate) says.Add($"by {after.TargetDate:MMM d, yyyy}");
        if (after.Note != before.Note) says.Add($"note “{after.Note}”");
        return ProposedChange.Edit(EntityKind.Wish, before, after, $"Change “{before.Name}”: {string.Join(" · ", says)}");
    }
}
