using System.Text.Json.Nodes;
using Amiki.Application.Data;
using Amiki.Domain.Assistant;
using Amiki.Domain.Finance;
using Microsoft.EntityFrameworkCore;

namespace Amiki.Application.Assistant.Tools.Lookups;

public sealed class ListPlansTool(IAmikiDb db) : ILookupTool
{
    public ToolDefinition Definition { get; } = ToolDefinition.Create("list_plans",
        "The user's What if plans: possible spending and income on top of the balance they started from, what would be left, and the lowest point along the way. Nothing in a plan has really happened.",
        AssistantArea.Money);

    public async Task<JsonNode> RunAsync(ToolArguments args, DateTime today, CancellationToken ct)
    {
        var plans = await db.Plans.AsNoTracking().Where(p => p.ArchivedAt == null).OrderByDescending(p => p.CreatedAt).ToListAsync(ct);
        return ToolResult.Rows(plans.Select(p =>
        {
            var (balance, date) = p.Lowest();
            return new JsonObject
            {
                ["name"] = p.Name,
                ["started_from"] = p.StartBalance,
                ["started_on"] = ToolResult.Day(p.StartDate),
                ["left_over"] = p.LeftOver,
                ["lowest_balance"] = balance,
                ["lowest_on"] = ToolResult.Day(date),
                ["items"] = new JsonArray([.. p.Timeline.Take(ToolResult.MaxRows).Select(i => (JsonNode)new JsonObject
                {
                    ["name"] = i.Name,
                    ["kind"] = i.Kind == TxKind.Income ? "money in" : "money out",
                    ["amount"] = i.Amount,
                    ["when"] = i.Date == p.StartDate ? "now" : i.Date.ToString("MMMM yyyy"),
                })]),
            };
        }));
    }
}
