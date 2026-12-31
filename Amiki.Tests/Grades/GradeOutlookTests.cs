namespace Amiki.Tests.Grades;

public class GradeOutlookTests
{
    private static readonly DateTime Today = new(2026, 12, 31);
    private static readonly Semester Now = new(2026, Term.First);

    private static Subject Took(decimal? grade, decimal units = 3, bool counts = true, Semester? semester = null) =>
        new() { Name = "Math", Units = units, Grade = grade, Counts = counts, Semester = semester ?? Now };

    /// <summary>150 units, 3 semesters to go.</summary>
    private static GradeGoal Goal(decimal? average = null, decimal? units = null) => new()
    {
        TotalUnits = 150, LastSemester = Now.FullSemestersLater(3), EarlierAverage = average, EarlierUnits = units,
        EarlierThrough = average is null ? null : Now,
    };

    [Fact]
    public void Units_weigh_the_average_and_uncounted_or_ungraded_subjects_dont()
    {
        var outlook = new GradeOutlook([Took(1.00m, 5), Took(2.00m, 3), Took(5.00m, 2, counts: false), Took(null)], null, Today);
        Assert.Equal(8, outlook.Units);
        Assert.Equal(1.375m, outlook.Average);
    }

    [Fact]
    public void Getting_exactly_what_it_says_lands_exactly_on_the_cutoff()
    {
        // 99 units at 1.50 = 148.5; 1.45 x 150 = 217.5; so 69 over the last 51 units.
        var outlook = new GradeOutlook([], Goal(1.50m, 99), Today);
        var need = outlook.NeedFor(Honors.Magna)!;

        Assert.Equal((51m, 3, 17m), (outlook.UnitsLeft, outlook.SemestersLeft, outlook.NextUnits));
        Assert.Equal(69m / 51, need.Average);
        Assert.Equal(1.45m, Math.Round((148.5m + need.Average * 51) / 150, 10));
        Assert.Equal(Reach.Open, need.Reach);
    }

    [Fact]
    public void The_mix_of_real_grades_makes_it_and_one_more_lower_unit_doesnt()
    {
        var need = new GradeOutlook([], Goal(1.50m, 99), Today).NeedFor(Honors.Magna)!;
        var mix = need.Mix()!;

        Assert.Equal((1.25m, 1.50m, 21m), (mix.Better, mix.Lower, mix.LowerUnits));
        decimal Final(decimal lower) => (148.5m + lower * mix.Lower + (51 - lower) * mix.Better) / 150;
        Assert.True(Final(21) <= 1.45m);
        Assert.True(Final(22) > 1.45m);
    }

    [Theory]
    [InlineData(1.90, Reach.Gone)]
    [InlineData(1.50, Reach.Open)]
    public void Reach_depends_on_where_you_are(decimal average, Reach expected) =>
        Assert.Equal(expected, new GradeOutlook([], Goal(average, 99), Today).ReachOf(Honors.Magna));

    [Fact]
    public void With_nothing_left_the_cutoff_isnt_rounded()
    {
        Assert.Equal(Reach.Safe, new GradeOutlook([], Goal(1.45m, 150), Today).ReachOf(Honors.Magna));
        Assert.Equal(Reach.Gone, new GradeOutlook([], Goal(1.4501m, 150), Today).ReachOf(Honors.Magna));
        Assert.Null(new GradeOutlook([], Goal(1.45m, 150), Today).NeedFor(Honors.Magna));
    }

    [Fact]
    public void A_failed_subject_weighs_on_the_average_but_its_units_are_still_to_do()
    {
        var outlook = new GradeOutlook([Took(5.00m), Took(1.00m)], Goal(), Today);
        Assert.Equal((6m, 3.00m, 147m), (outlook.Units, outlook.Average, outlook.UnitsLeft));
    }

    [Fact]
    public void Subjects_inside_the_earlier_average_arent_counted_twice()
    {
        var outlook = new GradeOutlook([Took(3.00m), Took(1.00m, semester: Now.Next)], Goal(1.50m, 99), Today);
        Assert.Equal((102m, 2), (outlook.Units, outlook.SemestersLeft));
    }

    [Fact]
    public void Without_grades_the_current_semester_is_still_to_come() =>
        Assert.Equal(4, new GradeOutlook([], Goal(), Today).SemestersLeft);

    [Fact]
    public void A_better_next_semester_leaves_more_room_after_it()
    {
        var outlook = new GradeOutlook([Took(null, 12, semester: Now.Next)], Goal(1.50m, 99), Today);
        Assert.Equal(12, outlook.NextUnits);

        var cases = outlook.NextSemesterCases(Honors.Magna);
        Assert.Equal((69m - 12) / 39, cases[0].After.Average);
        Assert.Equal(cases.OrderByDescending(c => c.After.Average), cases);
    }

    [Theory]
    [InlineData("PE 2", false)]
    [InlineData("nstp1", false)]
    [InlineData("PEd 101", true)]
    [InlineData("Math 21", true)]
    public void PE_and_NSTP_usually_dont_count(string name, bool counts) => Assert.Equal(counts, Subject.UsuallyCounts(name));

    [Fact]
    public void Grades_and_goals_that_cant_be_are_refused()
    {
        Assert.Null(Took(1.25m).Validate());
        Assert.NotNull(Took(1.30m).Validate());
        Assert.NotNull(Took(1.25m, 0).Validate());
        Assert.Null(Goal(1.5m, 99).Validate());
        Assert.NotNull(Goal(1.5m, 151).Validate());
        Assert.NotNull(Goal(1.5m).Validate());
        Assert.NotNull(new GradeGoal { LastSemester = Now }.Validate());
    }
}
