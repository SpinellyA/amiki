using Amiki.Domain.Grades;

namespace Amiki.Api.Endpoints;

/// <summary>Grades: /api/subjects and /api/grade-goals (list / save / delete each).</summary>
public static class GradesEndpoints
{
    public static void MapGrades(this RouteGroupBuilder api)
    {
        api.MapEntity<Subject>("subjects");
        api.MapEntity<GradeGoal>("grade-goals");
    }
}
