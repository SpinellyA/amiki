namespace Amiki.Domain.Grades;

/// <summary>If the next semester averages <paramref name="Average"/>, this is what the ones after it need.</summary>
public sealed record NextSemesterCase(decimal Average, GradeNeed After);
