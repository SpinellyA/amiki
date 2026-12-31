namespace Amiki.Domain.Grades;

/// <summary>The average a number of units has to have. Lower is harder.</summary>
public sealed record GradeNeed(decimal Average, decimal Units)
{
    public Reach Reach => Average < GradeScale.Best ? Reach.Gone : Average >= GradeScale.LowestPass ? Reach.Safe : Reach.Open;

    /// <summary>The same thing in real grades: how many units may get the lower of two neighboring grades if the rest get the better one.</summary>
    public GradeMix? Mix()
    {
        if (Reach != Reach.Open) return null;
        var better = Math.Floor(Average / GradeScale.Step) * GradeScale.Step;
        return new(better, better + GradeScale.Step, Math.Floor((Average - better) / GradeScale.Step * Units));
    }
}
