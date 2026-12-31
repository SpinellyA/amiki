namespace Amiki.Domain.Grades;

/// <param name="LowerUnits">At most this many units may get <paramref name="Lower"/>; the others need <paramref name="Better"/>.</param>
public sealed record GradeMix(decimal Better, decimal Lower, decimal LowerUnits);
