using System.Globalization;

namespace Amiki.Modules.Grades;

/// <summary>
/// How grades are written. Rounding never flatters: an average is rounded up and a needed one down,
/// so 1.4501 doesn't look like it made 1.45.
/// </summary>
public static class GradeFormat
{
    public static string Grade(decimal grade) => grade.ToString("0.00", CultureInfo.InvariantCulture);

    public static string Average(decimal average) => (Math.Ceiling(average * 10000) / 10000).ToString("0.0000", CultureInfo.InvariantCulture);

    public static string Need(decimal average) => Grade(Math.Floor(average * 100) / 100);

    public static string Units(decimal units) => $"{units.ToString("0.##", CultureInfo.InvariantCulture)} {(units == 1 ? "unit" : "units")}";

    public static string Semesters(int count) => count == 1 ? "1 semester" : $"{count} semesters";

    /// <summary>A need in a table cell or a short line.</summary>
    public static string Short(GradeNeed need) => need.Reach switch
    {
        Reach.Gone => "Out of reach",
        Reach.Safe => "Just pass",
        _ => $"{Need(need.Average)} or better",
    };

    public static string Mix(GradeMix mix, decimal units) => mix.LowerUnits < 1
        ? $"That's {Grade(mix.Better)} in almost everything."
        : $"For example: {Grade(mix.Better)} in most subjects, with up to {mix.LowerUnits:0} of the {Units(units)} at {Grade(mix.Lower)}.";
}
