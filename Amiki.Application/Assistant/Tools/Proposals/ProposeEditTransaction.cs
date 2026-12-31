using Amiki.Application.Data;
using Amiki.Domain;
using Amiki.Domain.Assistant;
using Amiki.Domain.Finance;
using Microsoft.EntityFrameworkCore;

namespace Amiki.Application.Assistant.Tools.Proposals;

public sealed class ProposeEditTransaction(IAmikiDb db) : IProposalTool
{
    public ToolDefinition Definition { get; } = ToolDefinition.Create("propose_edit_transaction",
        "Suggest correcting money already logged: the amount, note, category, account or date. Find it with list_transactions first. Give only what changes.",
        AssistantArea.Money, """
        {"type":"object","properties":{
          "id":{"type":"string","description":"From list_transactions"},
          "amount":{"type":"number"},
          "note":{"type":"string"},
          "category":{"type":"string","description":"One of the user's categories"},
          "account":{"type":"string","description":"One of the user's accounts"},
          "date":{"type":"string","description":"yyyy-MM-dd"}},
         "required":["id"]}
        """);

    public async Task<AssistantProposal> ProposeAsync(ToolArguments args, DateTime today, CancellationToken ct)
    {
        var before = await LoggedMoney.FindAsync(db, args, ct);
        var after = before.Clone();
        after.Amount = args.Amount("amount") is { } amount ? Math.Round(amount, 2) : before.Amount;
        after.Note = args.Text("note") ?? before.Note;
        after.Date = args.Date("date") ?? before.Date;
        if (args.Text("category") is { } category)
            after.Category = Real(category, await db.Categories.Where(c => c.Kind == before.Kind && c.Name != Category.BalanceFix && c.Name != Category.Fees).Select(c => c.Name).ToListAsync(ct), "category");
        if (args.Text("account") is { } account)
            after.Account = Real(account, await db.Accounts.Select(a => a.Name).ToListAsync(ct), "account");
        return ProposedChange.Edit(EntityKind.Transaction, before, after, $"Correct “{before.Describe()}” ({before.Date:MMM d}) → {after.Describe()} ({after.Date:MMM d})");
    }

    private static string Real(string name, IReadOnlyList<string> known, string what) =>
        KnownNames.Match(name, known) ?? throw new ToolException($"There's no {what} called '{name}'. There are: {string.Join(", ", known)}.");
}
