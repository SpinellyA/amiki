using System.Text.Json.Serialization;

namespace Amiki.Domain.Grades;

/// <summary>A subject you took or are taking.</summary>
public sealed class Subject : IEntity
{
    public const int MaxName = 60;
    public const decimal MaxUnits = 30;

    private static readonly string[] UsuallyLeftOut = ["PE", "NSTP", "PATHFIT", "CWTS", "LTS", "ROTC"];

    public Guid Id { get; init; } = Guid.NewGuid();
    public Semester Semester { get; set; }
    public string Name { get; set; } = "";
    public decimal Units { get; set; } = 3;

    /// <summary>Null while there's no number yet: still taking it, or an INC.</summary>
    public decimal? Grade { get; set; }

    /// <summary>Whether it's part of the average for honors.</summary>
    public bool Counts { get; set; } = true;

    public DateTime CreatedAt { get; init; } = DateTime.Now;

    /// <summary>Its units are done. A failed subject still weighs on the average but has to be taken again.</summary>
    [JsonIgnore]
    public bool IsPassed => Grade <= GradeScale.LowestPass;

    /// <summary>A first guess from the name ("PE 2", "NSTP 1"), for you to correct.</summary>
    public static bool UsuallyCounts(string name) =>
        !UsuallyLeftOut.Contains(new string([.. name.Trim().TakeWhile(char.IsLetter)]), StringComparer.OrdinalIgnoreCase);

    public Subject Clone() => (Subject)MemberwiseClone();

    public string? Validate() =>
        string.IsNullOrWhiteSpace(Name) ? "Type the subject."
        : Name.Length > MaxName ? $"That name is too long ({MaxName} characters max)."
        : !Semester.IsValid ? "Pick the semester."
        : Units is <= 0 or > MaxUnits ? "Check the units."
        : Grade is { } grade && !GradeScale.All.Contains(grade) ? "That isn't a grade UP gives."
        : null;
}
