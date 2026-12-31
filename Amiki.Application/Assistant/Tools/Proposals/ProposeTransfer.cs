using Amiki.Application.Data;
using Amiki.Domain;
using Amiki.Domain.Assistant;
using Amiki.Domain.Finance;
using Microsoft.EntityFrameworkCore;

namespace Amiki.Application.Assistant.Tools.Proposals;

public sealed class ProposeTransfer(IAmikiDb db) : IProposalTool
{
    public ToolDefinition Definition { get; } = ToolDefinition.Create("propose_transfer",
        "Suggest logging money the user moved between two of their own accounts (e.g. 'cashed in 500 to GCash'). Not for spending or income. It only records it in Amiki; no real money moves.",
        AssistantArea.Money, """
        {"type":"object","properties":{
          "from_account":{"type":"string"},
          "to_account":{"type":"string"},
          "amount":{"type":"number","description":"What arrives"},
          "fee":{"type":"number","description":"Charged on top, if any"},
          "date":{"type":"string","description":"yyyy-MM-dd; omit for today"},
          "note":{"type":"string"}},
         "required":["from_account","to_account","amount"]}
        """);

    public async Task<AssistantProposal> ProposeAsync(ToolArguments args, DateTime today, CancellationToken ct)
    {
        var accounts = await db.Accounts.AsNoTracking().Select(a => a.Name).ToListAsync(ct);
        var transfer = new Transfer
        {
            From = Account("from_account"), To = Account("to_account"),
            Amount = Math.Round(args.Amount("amount") ?? 0, 2), Fee = Math.Round(args.Amount("fee") ?? 0, 2),
            Date = args.Date("date") ?? today, Note = args.Text("note") ?? "",
        };
        return ProposedChange.Add(EntityKind.Transfer, transfer, $"Log a transfer: {transfer.Describe()} · {transfer.Date:MMM d}");

        string Account(string key) => KnownNames.Match(args.Text(key), accounts)
            ?? throw new ToolException($"'{key}' must be one of: {string.Join(", ", accounts)}.");
    }
}
