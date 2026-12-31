using Amiki.Domain.Assistant;
using Amiki.Domain.Finance;

namespace Amiki.Application.Assistant.Tools.Proposals;

public sealed class ProposeSetBudget : IProposalTool
{
    public ToolDefinition Definition { get; } = ToolDefinition.Create("propose_set_budget",
        "Suggest a spending budget for a week or a month. It replaces the one that period has. Look at spending first when they ask what a good budget is.",
        AssistantArea.Money, """
        {"type":"object","properties":{
          "period":{"type":"string","enum":["week","month"]},
          "amount":{"type":"number","description":"Pesos; 0 turns the budget off"},
          "date":{"type":"string","description":"Any day in that week or month, yyyy-MM-dd; omit for the current one"},
          "only_this_one":{"type":"boolean","description":"True if it shouldn't carry on to the periods after"}},
         "required":["period","amount"]}
        """);

    public Task<AssistantProposal> ProposeAsync(ToolArguments args, DateTime today, CancellationToken ct)
    {
        var length = args.Text("period") == "week" ? PeriodLength.Week : PeriodLength.Month;
        var period = MoneyPeriod.Containing(length, args.Date("date") ?? today);
        var budget = Budget.For(period, args.Amount("amount") ?? throw new ToolException("'amount' is required."), repeats: !args.Flag("only_this_one"));
        var which = length == PeriodLength.Week ? $"the week of {period.Start:MMM d}" : $"{period.Start:MMMM yyyy}";
        var says = budget.Amount == 0 ? $"Turn the budget off from {which}"
            : $"Set the budget for {which} to {Money.Format(budget.Amount)}{(budget.Repeats ? $", and every {(length == PeriodLength.Week ? "week" : "month")} after" : "")}";
        return Task.FromResult(ProposedChange.Add(EntityKind.Budget, budget, says));
    }
}
