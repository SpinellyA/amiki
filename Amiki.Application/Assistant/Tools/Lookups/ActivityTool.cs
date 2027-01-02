using System.Text.Json.Nodes;
using Amiki.Application.Data;
using Amiki.Contracts.Desktop;
using Amiki.Domain.Activity;
using Amiki.Domain.Assistant;
using Microsoft.EntityFrameworkCore;

namespace Amiki.Application.Assistant.Tools.Lookups;

public sealed class ActivityTool(IAmikiDb db) : ILookupTool
{
    private const int DefaultDays = 7;

    public ToolDefinition Definition { get; } = ToolDefinition.Create("computer_activity",
        "How the user spent time on their PC: minutes per app and website, sorted by them as productive, neutral or brainrot (or not sorted yet), with totals per day. Use for productivity, screen time, distractions or 'what was I doing'. Goes back about a month. Their phone isn't included. The numbers are already added up; don't recalculate them. Be honest but don't shame them; Incognito is private, so mention it only if they ask about it.",
        AssistantArea.Activity, """
        {"type":"object","properties":{
          "from":{"type":"string","description":"yyyy-MM-dd, inclusive; omit for the last 7 days"},
          "to":{"type":"string","description":"yyyy-MM-dd, inclusive; omit for today"}}}
        """);

    public async Task<JsonNode> RunAsync(ToolArguments args, DateTime today, CancellationToken ct)
    {
        var (from, to) = args.DateRange(today, defaultFrom: today.AddDays(1 - DefaultDays));
        if (await db.SharedActivity.AsNoTracking().FirstOrDefaultAsync(ct) is not { Days.Count: > 0 } shared)
            return new JsonObject { ["note"] = "Nothing has arrived yet. Activity has to be turned on in Amy, and Amiki has to be open in the browser on that PC for it to get here." };

        var days = shared.Days
            .Where(d => d.Date >= DateOnly.FromDateTime(from) && d.Date < DateOnly.FromDateTime(to) && d.Items.Count > 0)
            .OrderByDescending(d => d.Date).ToList();
        var items = days.SelectMany(d => d.Items).GroupBy(i => i.Name)
            .Select(g => (Name: g.Key, Time: Sum(g))).OrderByDescending(i => i.Time.Total);

        var result = ToolResult.Rows(items.Select(i => Row("name", i.Name, i.Time)));
        result["all_together"] = Row("days_with_data", days.Count, Sum(days.SelectMany(d => d.Items)));
        result["days"] = new JsonArray([.. days.Select(d =>
        {
            var row = Row("date", ToolResult.Day(d.Date.ToDateTime(TimeOnly.MinValue))!, Sum(d.Items));
            if (d.Rough) row["rough"] = "guessed from Chrome's history, without apps";
            return row;
        })]);
        result["goes_back_to"] = ToolResult.Day(shared.Days.Min(d => d.Date).ToDateTime(TimeOnly.MinValue));
        result["last_updated"] = shared.UpdatedAt.ToString("yyyy-MM-dd HH:mm");
        return result;
    }

    private static ActivityTime Sum(IEnumerable<SharedItem> items) => items.Aggregate(new ActivityTime(),
        (sum, i) => sum + new ActivityTime(i.Productive, i.Neutral, i.Brainrot, i.Unsorted));

    // Kinds without time are left out, to keep the answer short.
    private static JsonObject Row(string label, JsonNode value, ActivityTime minutes)
    {
        var row = new JsonObject { [label] = value, ["total_minutes"] = minutes.Total };
        foreach (var kind in Enum.GetValues<ActivityKind>())
            if (minutes.Of(kind) > 0) row[$"{kind.ToString().ToLowerInvariant()}_minutes"] = minutes.Of(kind);
        if (minutes.ProductivePercent is { } percent) row["productive_percent"] = percent;
        return row;
    }
}
