using System.Text.Json.Serialization;

namespace Amiki.Domain.Grades;

/// <summary>The honor you're after, and how much of your course is left to get there.</summary>
public sealed class GradeGoal : IEntity
{
    /// <summary>There's only ever one per person; this is its id.</summary>
    public static readonly Guid SingleId = Guid.Parse("96ade000-0000-4000-8000-000000000001");

    public const decimal MaxTotalUnits = 400;

    public Guid Id { get; init; } = SingleId;
    public Honors Target { get; set; } = Honors.Magna;

    /// <summary>Units in the whole course that are part of the average.</summary>
    public decimal TotalUnits { get; set; }

    public Semester LastSemester { get; set; }

    /// <summary>
    /// For semesters you don't want to type subject by subject: their average, units, and the last
    /// one they include. All three or none.
    /// </summary>
    public decimal? EarlierAverage { get; set; }
    public decimal? EarlierUnits { get; set; }
    public Semester? EarlierThrough { get; set; }

    [JsonIgnore]
    public bool HasEarlier => EarlierAverage is not null && EarlierUnits is not null && EarlierThrough is not null;

    /// <summary>Whether a semester is already inside the earlier average, so its subjects aren't counted twice.</summary>
    public bool Covers(Semester semester) => HasEarlier && semester.CompareTo(EarlierThrough!.Value) <= 0;

    public GradeGoal Clone() => (GradeGoal)MemberwiseClone();

    public string? Validate() =>
        Id != SingleId ? "There's only one grade goal."
        : !Enum.IsDefined(Target) ? "Pick an honor."
        : TotalUnits is <= 0 or > MaxTotalUnits ? "Check the units in your course."
        : !LastSemester.IsValid ? "Pick your last semester."
        : !HasEarlier && (EarlierAverage is not null || EarlierUnits is not null || EarlierThrough is not null) ? "Fill in the earlier average, its units and its last semester."
        : EarlierAverage is < GradeScale.Best or > GradeScale.Worst ? "The earlier average is between 1.00 and 5.00."
        : EarlierUnits is <= 0 || EarlierUnits > TotalUnits ? "The earlier units can't be more than the whole course."
        : EarlierThrough is { IsValid: false } ? "Pick the semester the earlier average runs through."
        : null;
}
