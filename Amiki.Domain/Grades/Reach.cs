namespace Amiki.Domain.Grades;

public enum Reach
{
    /// <summary>Not even all 1.00s would do it.</summary>
    Gone,
    /// <summary>It depends on the grades still to come.</summary>
    Open,
    /// <summary>It's yours as long as you pass everything.</summary>
    Safe,
}
