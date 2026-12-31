namespace Amiki.Domain.Grades;

/// <summary>What UP asks for each honor. The average has to be this or lower, without rounding.</summary>
public static class HonorsRules
{
    public static decimal Cutoff(this Honors honors) => honors switch
    {
        Honors.Summa => 1.20m,
        Honors.Magna => 1.45m,
        _ => 1.75m,
    };

    public static string Name(this Honors honors) => honors switch
    {
        Honors.Summa => "Summa cum laude",
        Honors.Magna => "Magna cum laude",
        _ => "Cum laude",
    };
}
