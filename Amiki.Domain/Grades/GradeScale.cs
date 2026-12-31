namespace Amiki.Domain.Grades;

/// <summary>UP's grades: 1.00 is the best, 3.00 the lowest pass, 4.00 conditional and 5.00 a fail.</summary>
public static class GradeScale
{
    public const decimal Best = 1.00m;
    public const decimal LowestPass = 3.00m;
    public const decimal Worst = 5.00m;

    /// <summary>Between two passing grades that are next to each other.</summary>
    public const decimal Step = 0.25m;

    public static readonly IReadOnlyList<decimal> All = [1.00m, 1.25m, 1.50m, 1.75m, 2.00m, 2.25m, 2.50m, 2.75m, 3.00m, 4.00m, 5.00m];
}
