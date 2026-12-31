using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Nodes;
using Amiki.Api.Users;
using Amiki.Application.Assistant;
using Amiki.Application.Data;
using Microsoft.Extensions.DependencyInjection;

namespace Amiki.Tests.Integration;

/// <summary>Her tools on a real database. Each card's changes are then saved through the API, as the app would.</summary>
[Collection(AmikiAppCollection.Name)]
public class AssistantToolTests(AmikiApp app)
{
    private static readonly JsonSerializerOptions Json = AmikiApp.Json;
    private static readonly DateTime Today = new(2026, 12, 31);

    [Fact]
    public async Task A_semester_of_grades_and_a_goal_answer_what_do_i_need()
    {
        var person = await PersonAsync();
        var goal = await person.ProposeAsync("propose_set_grade_goal", """{"honor":"magna","course_units":150,"semesters_after_this_one":3,"average_so_far":1.5123,"units_so_far":80,"average_includes_current_semester":false}""");
        await person.SaveAsync<GradeGoal>("grade-goals", goal);
        var grades = await person.ProposeAsync("propose_add_grades", """{"subjects":[{"name":"Math 21","units":3,"grade":1.75},{"name":"PE 2","units":2,"grade":1}]}""");
        Assert.Equal("Save for 1st sem 2026–27: Math 21 (3u) 1.75 · PE 2 (2u) 1.00, not counted", grades.Describe());
        await person.SaveAsync<Subject>("subjects", grades);

        var seen = await person.LookAsync("grades");
        Assert.Equal(1.5209m, seen["average_so_far"]!.GetValue<decimal>());
        Assert.Equal("1.36 or better", seen["needed_average_in_everything_left"]!["Magna cum laude"]!.GetValue<string>());

        // Correcting it edits the same subject.
        var fix = await person.ProposeAsync("propose_add_grades", """{"subjects":[{"name":"math 21","grade":1.5}]}""");
        Assert.False(Assert.Single(fix.Changes!).IsNew);
        await Assert.ThrowsAsync<ToolException>(() => person.ProposeAsync("propose_add_grades", """{"subjects":[{"name":"CS 11","units":3,"grade":1.3}]}"""));
        await Assert.ThrowsAsync<ToolException>(() => person.ProposeAsync("propose_add_grades", """{"subjects":[{"name":"CS 11","grade":1.25}]}"""));
    }

    [Theory]
    [InlineData("true")]
    [InlineData("false")]
    public async Task Semesters_are_counted_from_the_current_one_whatever_the_average_includes(string included)
    {
        var person = await PersonAsync();
        var goal = await person.ProposeAsync("propose_set_grade_goal", $$"""{"course_units":150,"semesters_after_this_one":3,"average_so_far":1.5,"units_so_far":90,"average_includes_current_semester":{{included}}}""");
        Assert.Equal(new Semester(2027, Term.Second), goal.Changes![0].ApplyTo<GradeGoal>(null).LastSemester);
        await Assert.ThrowsAsync<ToolException>(() => person.ProposeAsync("propose_set_grade_goal", """{"honor":"magna"}"""));
    }

    [Fact]
    public async Task Tasks_can_be_edited_and_time_planned_without_overlaps()
    {
        var person = await PersonAsync();
        var lab = new TaskItem { Title = "Lab 3 write-up", Due = Today, Notes = "keep" };
        await person.PutAsync("tasks", lab);
        await person.PutAsync("tasks", new TaskItem { Title = "Lab 4 write-up" });

        var edit = await person.ProposeAsync("propose_edit_task", """{"task":"lab 3","due":"2027-01-04","priority":"high"}""");
        Assert.Equal("Change “Lab 3 write-up”: due Mon, Jan 4 · high priority", edit.Describe());
        await person.SaveAsync("tasks", edit, lab);
        Assert.Equal((new DateTime(2027, 1, 4), "keep"), (await person.AllAsync<TaskItem>("tasks")).Where(t => t.Id == lab.Id).Select(t => (t.Due!.Value, t.Notes!)).Single());
        Assert.Contains("More than one", (await Assert.ThrowsAsync<ToolException>(() => person.ProposeAsync("propose_delete_task", """{"task":"write-up"}"""))).Message);

        var plan = await person.ProposeAsync("propose_plan_time", """{"blocks":[{"for":"Lunch","start":"12:00","end":"13:00"},{"for":"lab 3 write-up","start":"13:00","end":"14:30"}]}""");
        Assert.Equal("Plan Thu, Dec 31: Lunch, 12:00 PM to 1:00 PM · Lab 3 write-up, 1:00 PM to 2:30 PM", plan.Describe());
        await person.SaveAsync<TimeBlock>("time-blocks", plan);
        Assert.Contains(await person.AllAsync<TimeBlock>("time-blocks"), b => b.TaskId == lab.Id);
        await Assert.ThrowsAsync<ToolException>(() => person.ProposeAsync("propose_plan_time", """{"blocks":[{"for":"Gym","start":"12:30","end":"13:30"}]}"""));
        await Assert.ThrowsAsync<ToolException>(() => person.ProposeAsync("propose_move_time", """{"block":"lunch","start":"13:30"}"""));
        Assert.Contains("11:00 AM to 12:00 PM", (await person.ProposeAsync("propose_move_time", """{"block":"lunch","start":"11:00"}""")).Describe());
    }

    [Fact]
    public async Task Logged_money_can_be_corrected_but_balance_check_fixes_cant()
    {
        var person = await PersonAsync();
        var lunch = new Transaction { Date = Today, Amount = 100, Kind = TxKind.Expense, Category = "Food", Account = "Cash", Note = "Lunch" };
        var fix = new Transaction { Date = Today, Amount = 5, Kind = TxKind.Expense, Category = Category.BalanceFix, Account = "Cash" };
        await person.PutAsync("transactions", lunch);
        await person.PutAsync("transactions", fix);

        var listed = await person.LookAsync("list_transactions", """{"from":"2026-12-31","to":"2026-12-31","search":"lunch"}""");
        var id = listed["items"]![0]!["id"]!.GetValue<string>();
        var edit = await person.ProposeAsync("propose_edit_transaction", $$"""{"id":"{{id}}","amount":200,"account":"gcash"}""");
        await person.SaveAsync("transactions", edit, lunch);
        Assert.Contains(await person.AllAsync<Transaction>("transactions"), t => t is { Amount: 200, Account: "GCash", Note: "Lunch" });

        await Assert.ThrowsAsync<ToolException>(() => person.ProposeAsync("propose_remove_transaction", $$"""{"id":"{{fix.Id}}"}"""));
        await Assert.ThrowsAsync<ToolException>(() => person.ProposeAsync("propose_edit_transaction", $$"""{"id":"{{id}}","category":"Nope"}"""));
    }

    [Fact]
    public async Task Transfers_budgets_plans_and_wishes_all_save()
    {
        var person = await PersonAsync();
        await person.SaveAsync<Transfer>("transfers", await person.ProposeAsync("propose_transfer", """{"from_account":"landbank","to_account":"gcash","amount":500,"fee":15}"""));
        Assert.Equal(500, (await person.LookAsync("list_transfers"))["items"]![0]!["amount"]!.GetValue<decimal>());

        var budget = await person.ProposeAsync("propose_set_budget", """{"period":"month","amount":3000}""");
        Assert.Equal("Set the budget for December 2026 to ₱3,000, and every month after", budget.Describe());
        await person.SaveAsync<Budget>("budgets", budget);

        await person.SaveAsync<Plan>("plans", await person.ProposeAsync("propose_what_if", """{"name":"New laptop","items":[{"name":"Laptop","kind":"out","amount":35000},{"name":"Allowance","kind":"in","amount":10000,"month":"2027-01-15"}]}"""));
        Assert.Equal("January 2027", (await person.LookAsync("list_plans"))["items"]![0]!["items"]![1]!["when"]!.GetValue<string>());

        var mouse = new WishItem { Name = "Wireless mouse", Price = 1200, Status = WishStatus.Saving };
        await person.PutAsync("wishlist", mouse);
        await person.PutAsync("wishlist-fund", new WishlistFund().SetTo(500, Today));
        Assert.Equal("Put ₱300 of wishlist money toward “Wireless mouse”", (await person.ProposeAsync("propose_put_toward_wish", """{"item":"mouse","amount":300}""")).Describe());
        await Assert.ThrowsAsync<ToolException>(() => person.ProposeAsync("propose_put_toward_wish", """{"item":"mouse","amount":600}"""));
        Assert.Equal("Move “Wireless mouse” to skipped", (await person.ProposeAsync("propose_edit_wish", """{"item":"mouse","move_to":"skipped"}""")).Describe());
        await person.SaveAsync("wishlist", await person.ProposeAsync("propose_edit_wish", """{"item":"mouse","price":999}"""), mouse);
        Assert.Equal(999, Assert.Single(await person.AllAsync<WishItem>("wishlist")).Price);
    }

    [Fact]
    public async Task Ideas_inbox_and_the_weekly_review_too()
    {
        var person = await PersonAsync();
        var idea = new Idea { Text = "Pomodoro groups", Tags = ["amiki"] };
        var note = new InboxItem { Text = "call mom" };
        await person.PutAsync("ideas", idea);
        await person.PutAsync("inbox", note);

        await person.SaveAsync("ideas", await person.ProposeAsync("propose_edit_idea", """{"idea":"pomodoro","status":"in_progress","add_tags":["#School"]}"""), idea);
        var saved = Assert.Single(await person.AllAsync<Idea>("ideas"));
        Assert.Equal((IdeaStatus.InProgress, "amiki school"), (saved.Status, string.Join(' ', saved.Tags)));
        Assert.Null(Assert.Single((await person.ProposeAsync("propose_clear_inbox_note", """{"note":"mom"}""")).Changes!).Values);

        await person.SaveAsync<WeeklyNote>("weekly-notes", await person.ProposeAsync("propose_weekly_note", """{"went_well":"Finals done"}"""));
        var more = await person.ProposeAsync("propose_weekly_note", """{"went_well":"Slept"}""");
        Assert.Equal("Finals done\nSlept", more.Changes![0].ApplyTo(Assert.Single(await person.AllAsync<WeeklyNote>("weekly-notes"))).WentWell);
    }

    [Fact]
    public async Task She_never_sees_someone_elses_things()
    {
        var (one, two) = (await PersonAsync(), await PersonAsync());
        await one.PutAsync("tasks", new TaskItem { Title = "Private errand" });
        await one.PutAsync("subjects", new Subject { Name = "Math 21", Semester = new Semester(2026, Term.First), Grade = 1 });

        await Assert.ThrowsAsync<ToolException>(() => two.ProposeAsync("propose_delete_task", """{"task":"errand"}"""));
        Assert.Equal(0, (await two.LookAsync("grades"))["count"]!.GetValue<int>());
    }

    private async Task<Person> PersonAsync()
    {
        var (id, email) = await app.AddPersonAsync();
        return new Person(app, id, email);
    }

    private sealed class Person(AmikiApp app, Guid id, string email)
    {
        private static readonly AssistantSettings Everything = new();

        public Task<AssistantProposal> ProposeAsync(string tool, string args) =>
            WithToolsAsync(services => services.GetRequiredService<AssistantProposals>().ProposeAsync(Call(tool, args), Today, CancellationToken.None));

        public Task<JsonNode> LookAsync(string tool, string args = "{}") => WithToolsAsync(services =>
        {
            var tools = services.GetRequiredService<AssistantTools>();
            return tools.RunAsync(Call(tool, args), tools.For(Everything), Today, CancellationToken.None);
        });

        public async Task PutAsync<T>(string path, T item) where T : IEntity
        {
            var response = await app.As(email).PutAsJsonAsync($"api/{path}/{item.Id}", item, Json);
            Assert.True(response.IsSuccessStatusCode, await response.Content.ReadAsStringAsync());
        }

        public async Task SaveAsync<T>(string path, AssistantProposal card, T? current = null) where T : class, IEntity
        {
            foreach (var change in card.Changes!) await PutAsync(path, change.ApplyTo(current));
        }

        public async Task<List<T>> AllAsync<T>(string path) => (await app.As(email).GetFromJsonAsync<List<T>>($"api/{path}", Json))!;

        private async Task<TResult> WithToolsAsync<TResult>(Func<IServiceProvider, Task<TResult>> use)
        {
            await using var scope = app.Services.CreateAsyncScope();
            scope.ServiceProvider.GetRequiredService<UserContext>().SignIn((await scope.ServiceProvider.GetRequiredService<IAmikiDb>().Users.FindAsync(id))!, null);
            return await use(scope.ServiceProvider);
        }

        private static ToolCall Call(string tool, string args) => new(tool, (JsonObject)JsonNode.Parse(args)!);
    }
}
