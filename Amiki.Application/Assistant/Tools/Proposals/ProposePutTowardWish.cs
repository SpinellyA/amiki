using Amiki.Application.Data;
using Amiki.Domain.Assistant;
using Amiki.Domain.Finance;
using Amiki.Domain.Wishlist;
using Microsoft.EntityFrameworkCore;

namespace Amiki.Application.Assistant.Tools.Proposals;

public sealed class ProposePutTowardWish(IAmikiDb db) : IProposalTool
{
    public ToolDefinition Definition { get; } = ToolDefinition.Create("propose_put_toward_wish",
        "Suggest putting wishlist money (already set aside) toward one wishlist item, or taking some back with a negative amount. See list_wishlist for how much there is.",
        AssistantArea.Money, """
        {"type":"object","properties":{
          "item":{"type":"string","description":"Words from its name"},
          "amount":{"type":"number","description":"Pesos; negative takes it back"}},
         "required":["item","amount"]}
        """);

    public async Task<AssistantProposal> ProposeAsync(ToolArguments args, DateTime today, CancellationToken ct)
    {
        var item = NamedMatch.Find(args.RequiredText("item", WishItem.MaxName), await db.Wishlist.AsNoTracking().Where(w => w.Status == WishStatus.Want || w.Status == WishStatus.Saving).ToListAsync(ct), w => w.Name, "open wishlist item");
        var pool = (await db.WishlistFunds.AsNoTracking().FirstOrDefaultAsync(ct))?.Amount ?? 0;
        var amount = Math.Round(args.Amount("amount") ?? 0, 2);
        var most = amount < 0 ? item.Saved : Math.Min(pool, item.Remaining);
        if (amount == 0 || Math.Abs(amount) > most)
            throw new ToolException($"There's {Money.Format(pool)} of wishlist money free; “{item.Name}” has {Money.Format(item.Saved)} and needs {Money.Format(item.Remaining)} more. The amount has to fit that.");
        return new AssistantProposal(Guid.NewGuid(), ProposalKind.PutTowardWish, item.Name, Amount: amount, WishId: item.Id);
    }
}
