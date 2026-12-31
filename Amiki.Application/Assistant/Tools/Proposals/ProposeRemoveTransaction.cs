using Amiki.Application.Data;
using Amiki.Domain.Assistant;

namespace Amiki.Application.Assistant.Tools.Proposals;

public sealed class ProposeRemoveTransaction(IAmikiDb db) : IProposalTool
{
    public ToolDefinition Definition { get; } = ToolDefinition.Create("propose_remove_transaction",
        "Suggest removing money logged by mistake or twice. Find it with list_transactions first.",
        AssistantArea.Money,
        """{"type":"object","properties":{"id":{"type":"string","description":"From list_transactions"}},"required":["id"]}""");

    public async Task<AssistantProposal> ProposeAsync(ToolArguments args, DateTime today, CancellationToken ct)
    {
        var logged = await LoggedMoney.FindAsync(db, args, ct);
        return ProposedChange.Remove(EntityKind.Transaction, logged.Id, $"Remove “{logged.Describe()}” ({logged.Date:MMM d})");
    }
}
