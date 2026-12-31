using Amiki.Application.Data;
using Amiki.Domain.Finance;
using Microsoft.EntityFrameworkCore;

namespace Amiki.Application.Assistant.Tools.Proposals;

/// <summary>A transaction she may suggest changing. Corrections from balance checks aren't: they're the record of a check.</summary>
public static class LoggedMoney
{
    public static async Task<Transaction> FindAsync(IAmikiDb db, ToolArguments args, CancellationToken ct)
    {
        var found = Guid.TryParse(args.Text("id"), out var id) ? await db.Transactions.AsNoTracking().FirstOrDefaultAsync(t => t.Id == id, ct) : null;
        if (found is null) throw new ToolException("There's no transaction with that id. Use list_transactions to find it.");
        return Category.IsCorrection(found.Category) ? throw new ToolException("That's a balance check's correction; it can only be changed in the app.") : found;
    }
}
