using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using Amiki.Api.Users;
using Amiki.Application.Assistant.Tools;
using Amiki.Application.Assistant.Tools.Lookups;
using Amiki.Application.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Amiki.Tests.Integration;

/// <summary>Activity from Amy: who may share it, and what Amiki is told.</summary>
[Collection(AmikiAppCollection.Name)]
public class SharedActivityTests(AmikiApp app)
{
    private static readonly string Address = $"api/shared-activity/{SharedActivity.SingleId}";
    private static readonly DateOnly Saturday = new(2027, 1, 2);

    private static SharedActivity Two => new()
    {
        Days =
        [
            new(Saturday, false, [new("youtube.com", 30, 0, 90, 0), new("Visual Studio Code", 60, 0, 0, 0), new("🙈 Incognito", 0, 0, 0, 20)]),
            new(Saturday.AddDays(-10), true, [new("youtube.com", 0, 0, 500, 0)]),
        ],
    };

    [Fact]
    public async Task Amiki_gets_names_and_added_up_minutes()
    {
        (await app.As().PutAsJsonAsync(Address, Two, AmikiApp.Json)).EnsureSuccessStatusCode();
        try
        {
            var week = await LookAsync("{}");
            Assert.Equal(["youtube.com", "Visual Studio Code", "🙈 Incognito"], week["items"]!.AsArray().Select(i => i!["name"]!.GetValue<string>()));
            Assert.Equal((200, 50, 1), (Number(week, "all_together", "total_minutes"), Number(week, "all_together", "productive_percent"), Number(week, "all_together", "days_with_data")));

            var month = await LookAsync("""{"from":"2026-12-20"}""");
            Assert.Equal(620, month["items"]![0]!["total_minutes"]!.GetValue<int>());
            Assert.NotNull(month["days"]![1]!["rough"]);

            // A new save replaces everything.
            (await app.As().PutAsJsonAsync(Address, new SharedActivity(), AmikiApp.Json)).EnsureSuccessStatusCode();
            Assert.Null((await LookAsync("{}"))["items"]);
        }
        finally { await app.As().DeleteAsync(Address); }
    }

    [Fact]
    public async Task Only_the_owner_shares_and_only_while_its_on()
    {
        var (_, friend) = await app.AddPersonAsync();
        Assert.Equal(HttpStatusCode.BadRequest, (await app.As(friend).PutAsJsonAsync(Address, Two, AmikiApp.Json)).StatusCode);
        Assert.DoesNotContain("computer_activity", await app.As(friend).GetStringAsync("api/assistant/preview"));
        Assert.Contains("computer_activity", await app.As().GetStringAsync("api/assistant/preview"));

        var settings = $"api/assistant-settings/{AssistantSettings.SingleId}";
        (await app.As().PutAsJsonAsync(settings, new AssistantSettings { SeeActivity = false }, AmikiApp.Json)).EnsureSuccessStatusCode();
        try
        {
            Assert.Equal(HttpStatusCode.BadRequest, (await app.As().PutAsJsonAsync(Address, Two, AmikiApp.Json)).StatusCode);
            Assert.DoesNotContain("computer_activity", await app.As().GetStringAsync("api/assistant/preview"));
        }
        finally { await app.As().DeleteAsync(settings); }
    }

    [Fact]
    public void Too_much_or_broken_activity_is_refused()
    {
        Assert.Null(Two.Validate());
        Assert.NotNull(new SharedActivity { Days = [.. Enumerable.Range(0, 31).Select(i => new SharedDay(Saturday.AddDays(-i), false, []))] }.Validate());
        Assert.NotNull(new SharedActivity { Days = [new(Saturday, false, [new("x", -1, 0, 0, 0)])] }.Validate());
        Assert.NotNull(new SharedActivity { Days = [new(Saturday, false, [new("", 1, 0, 0, 0)])] }.Validate());
    }

    private async Task<JsonNode> LookAsync(string args)
    {
        await using var scope = app.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<IAmikiDb>();
        scope.ServiceProvider.GetRequiredService<UserContext>().SignIn(await db.Users.SingleAsync(u => u.Id == AppUser.OwnerId), null);
        return await new ActivityTool(db).RunAsync(new ToolArguments((JsonObject)JsonNode.Parse(args)!), Saturday.ToDateTime(TimeOnly.MinValue), default);
    }

    private static int Number(JsonNode node, string group, string name) => node[group]![name]!.GetValue<int>();
}
