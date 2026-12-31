using System.Net;
using System.Net.Http.Json;

namespace Amiki.Tests.Integration;

[Collection(AmikiAppCollection.Name)]
public class GradesApiTests(AmikiApp app)
{
    [Fact]
    public async Task Subjects_and_the_goal_save_exactly_and_only_for_their_person()
    {
        var (_, friend) = await app.AddPersonAsync();
        var semester = new Semester(2026, Term.First);
        var subject = new Subject { Name = "Math 21", Units = 4, Grade = 1.25m, Semester = semester };
        var goal = new GradeGoal { TotalUnits = 150, LastSemester = semester.FullSemestersLater(3), EarlierAverage = 1.5123m, EarlierUnits = 90, EarlierThrough = semester.Previous };

        (await app.As(friend).PutAsJsonAsync($"api/subjects/{subject.Id}", subject, AmikiApp.Json)).EnsureSuccessStatusCode();
        (await app.As(friend).PutAsJsonAsync($"api/grade-goals/{goal.Id}", goal, AmikiApp.Json)).EnsureSuccessStatusCode();

        var saved = Assert.Single((await app.As(friend).GetFromJsonAsync<List<Subject>>("api/subjects", AmikiApp.Json))!);
        Assert.Equal(("Math 21", 4m, 1.25m, semester, true), (saved.Name, saved.Units, saved.Grade, saved.Semester, saved.Counts));
        var savedGoal = Assert.Single((await app.As(friend).GetFromJsonAsync<List<GradeGoal>>("api/grade-goals", AmikiApp.Json))!);
        Assert.Equal((Honors.Magna, 1.5123m, goal.EarlierThrough, goal.LastSemester), (savedGoal.Target, savedGoal.EarlierAverage, savedGoal.EarlierThrough, savedGoal.LastSemester));
        Assert.Empty((await app.As().GetFromJsonAsync<List<Subject>>("api/subjects", AmikiApp.Json))!);

        subject.Grade = 1.30m;
        Assert.Equal(HttpStatusCode.BadRequest, (await app.As(friend).PutAsJsonAsync($"api/subjects/{subject.Id}", subject, AmikiApp.Json)).StatusCode);
    }
}
