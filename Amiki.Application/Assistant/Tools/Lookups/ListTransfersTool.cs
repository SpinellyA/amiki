using System.Text.Json.Nodes;
using Amiki.Application.Data;
using Amiki.Domain.Assistant;
using Microsoft.EntityFrameworkCore;

namespace Amiki.Application.Assistant.Tools.Lookups;

public sealed class ListTransfersTool(IAmikiDb db) : ILookupTool
{
    public ToolDefinition Definition { get; } = ToolDefinition.Create("list_transfers",
        "Money the user moved between their own accounts in a date range, newest first. Not spending or income, except the fee.",
        AssistantArea.Money, """
        {"type":"object","properties":{
          "from":{"type":"string","description":"yyyy-MM-dd, inclusive; omit for the start of this month"},
          "to":{"type":"string","description":"yyyy-MM-dd, inclusive; omit for today"}}}
        """);

    public async Task<JsonNode> RunAsync(ToolArguments args, DateTime today, CancellationToken ct)
    {
        var (from, to) = args.DateRange(today);
        var transfers = await db.Transfers.AsNoTracking().Where(t => t.Date >= from && t.Date < to)
            .OrderByDescending(t => t.Date).Take(ToolResult.MaxRows + 1).ToListAsync(ct);
        return ToolResult.Rows(transfers.Select(t => new JsonObject
        {
            ["date"] = ToolResult.Day(t.Date),
            ["from_account"] = t.From,
            ["to_account"] = t.To,
            ["amount"] = t.Amount,
            ["fee"] = t.Fee,
            ["note"] = t.Note,
        }));
    }
}
