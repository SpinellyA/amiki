namespace Amiki.Domain.Grades;

/// <summary>Where your average is, and what the rest of the course has to be for each honor.</summary>
public sealed class GradeOutlook
{
    private static readonly decimal[] Cases = [1.00m, 1.25m, 1.50m, 1.75m, 2.00m];

    private readonly decimal _weighted;

    public GradeOutlook(IEnumerable<Subject> subjects, GradeGoal? goal, DateTime today)
    {
        var counted = subjects.Where(s => s.Counts && goal?.Covers(s.Semester) != true).ToList();
        var graded = counted.Where(s => s.Grade is not null).ToList();
        var (earlierUnits, earlierAverage) = goal is { HasEarlier: true } ? (goal.EarlierUnits!.Value, goal.EarlierAverage!.Value) : (0, 0);

        Goal = goal;
        Units = earlierUnits + graded.Sum(s => s.Units);
        _weighted = earlierUnits * earlierAverage + graded.Sum(s => s.Units * s.Grade!.Value);
        if (goal is null) return;

        UnitsLeft = Math.Max(0, goal.TotalUnits - earlierUnits - graded.Where(s => s.IsPassed).Sum(s => s.Units));

        var done = graded.Select(s => s.Semester).ToList();
        if (goal.EarlierThrough is { } through) done.Add(through);
        DoneThrough = done.Count > 0 ? done.Max() : Semester.On(today).Previous;
        SemestersLeft = DoneThrough.FullSemestersUntil(goal.LastSemester);

        // Subjects already listed for the next semester say how big it is; otherwise it's an even share.
        var listed = counted.Where(s => s.Grade is null && s.Semester.CompareTo(DoneThrough) > 0)
            .GroupBy(s => s.Semester).MinBy(g => g.Key.Code)?.Sum(s => s.Units);
        NextUnits = SemestersLeft == 0 ? UnitsLeft : Math.Min(UnitsLeft, listed ?? Math.Round(UnitsLeft / SemestersLeft));
    }

    public GradeGoal? Goal { get; }

    /// <summary>Units in the average so far.</summary>
    public decimal Units { get; }

    /// <summary>Your average so far, or null without any grades.</summary>
    public decimal? Average => Units == 0 ? null : _weighted / Units;

    public decimal UnitsLeft { get; }

    /// <summary>The latest semester with grades. Without any, the one before now.</summary>
    public Semester DoneThrough { get; }

    public int SemestersLeft { get; }

    /// <summary>How many units the next semester has, or probably has.</summary>
    public decimal NextUnits { get; }

    /// <summary>What everything still to come has to average, or null when nothing is left.</summary>
    public GradeNeed? NeedFor(Honors honors) => UnitsLeft == 0 ? null : new((Budget(honors) - _weighted) / UnitsLeft, UnitsLeft);

    public Reach ReachOf(Honors honors) => NeedFor(honors)?.Reach ?? (Average <= honors.Cutoff() ? Reach.Safe : Reach.Gone);

    /// <summary>Your final average if everything left is a 1.00.</summary>
    public decimal BestPossible => Units + UnitsLeft == 0 ? GradeScale.Best : (_weighted + UnitsLeft * GradeScale.Best) / (Units + UnitsLeft);

    /// <summary>How the next semester changes what the ones after it need. Empty when it's the last one.</summary>
    public IReadOnlyList<NextSemesterCase> NextSemesterCases(Honors honors)
    {
        var after = UnitsLeft - NextUnits;
        return after <= 0 || SemestersLeft < 2 ? []
            : [.. Cases.Select(average => new NextSemesterCase(average, new((Budget(honors) - _weighted - average * NextUnits) / after, after)))];
    }

    /// <summary>The most that units times grades may add up to by the end.</summary>
    private decimal Budget(Honors honors) => honors.Cutoff() * (Units + UnitsLeft);
}
