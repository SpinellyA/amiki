using Amiki.Application.Finance;
using Amiki.Domain.Assistant;
using Amiki.Domain.Finance;

namespace Amiki.Application.Assistant.Tools.Proposals;

public sealed class ProposeWhatIf(MoneyBook money) : IProposalTool
{
    private const int MaxItems = 30;
    private const int MaxName = 200;

    public ToolDefinition Definition { get; } = ToolDefinition.Create("propose_what_if",
        "Suggest a What if plan: today's balance plus possible spending and income, to see what would be left. Good for 'can I afford X if I also…'.",
        AssistantArea.Money, """
        {"type":"object","properties":{
          "name":{"type":"string"},
          "items":{"type":"array","items":{"type":"object","properties":{
            "name":{"type":"string"},
            "kind":{"type":"string","enum":["out","in"]},
            "amount":{"type":"number"},
            "month":{"type":"string","description":"Any day in the month it happens, yyyy-MM-dd; omit for now"}},
           "required":["name","kind","amount"]}}},
         "required":["name","items"]}
        """);

    public async Task<AssistantProposal> ProposeAsync(ToolArguments args, DateTime today, CancellationToken ct)
    {
        var items = args.Items("items");
        if (items.Count is 0 or > MaxItems) throw new ToolException($"Give 1 to {MaxItems} items.");
        var thisMonth = new DateTime(today.Year, today.Month, 1);
        var plan = new Plan
        {
            Name = args.RequiredText("name", MaxName), StartBalance = (await money.AllAsync(ct)).TotalBalance, StartDate = today,
            Items = [.. items.Select(i => new PlanItem
            {
                Name = i.RequiredText("name", MaxName),
                Kind = i.Text("kind") == "in" ? TxKind.Income : TxKind.Expense,
                Amount = Math.Round(i.Amount("amount") ?? throw new ToolException("Every item needs an 'amount'."), 2),
                Date = i.Date("month") is { } date && new DateTime(date.Year, date.Month, 1) > thisMonth ? new DateTime(date.Year, date.Month, 1) : today,
            })],
        };
        return ProposedChange.Add(EntityKind.Plan, plan,
            $"Save the plan “{plan.Name}”: {string.Join(", ", plan.Timeline.Select(i => $"{i.Name} {Money.Signed(i.Signed)}"))} · {Money.Format(plan.LeftOver)} left");
    }
}
