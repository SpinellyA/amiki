using System.Text.Json.Serialization;

namespace Amiki.Domain.Grades;

/// <summary>One term of one school year.</summary>
/// <param name="Year">The year the school year starts: 2026 for 2026–27.</param>
public readonly record struct Semester(int Year, Term Term) : IComparable<Semester>
{
    /// <summary>Sorts in time order, and is how it's stored: 20261 is the first semester of 2026–27.</summary>
    [JsonIgnore]
    public int Code => Year * 10 + (int)Term;

    public static Semester FromCode(int code) => new(code / 10, (Term)(code % 10));

    [JsonIgnore]
    public string Name => Term switch
    {
        Term.First => $"1st sem {Year}–{(Year + 1) % 100:00}",
        Term.Second => $"2nd sem {Year}–{(Year + 1) % 100:00}",
        _ => $"Midyear {Year + 1}",
    };

    [JsonIgnore]
    public bool IsValid => Year is >= 2000 and <= 2100 && Enum.IsDefined(Term);

    [JsonIgnore]
    public Semester Next => Term == Term.Midyear ? new(Year + 1, Term.First) : new(Year, Term + 1);

    [JsonIgnore]
    public Semester Previous => Term == Term.First ? new(Year - 1, Term.Midyear) : new(Year, Term - 1);

    /// <summary>The one going on: first from August, second from January, midyear in June and July.</summary>
    public static Semester On(DateTime day) => day.Month switch
    {
        >= 8 => new(day.Year, Term.First),
        <= 5 => new(day.Year - 1, Term.Second),
        _ => new(day.Year - 1, Term.Midyear),
    };

    /// <summary>How many full semesters come after this one, up to and including <paramref name="last"/>. Midyears don't count.</summary>
    public int FullSemestersUntil(Semester last)
    {
        var count = 0;
        for (var at = Next; at.CompareTo(last) <= 0; at = at.Next)
            if (at.Term != Term.Midyear) count++;
        return count;
    }

    /// <summary>The full semester that comes <paramref name="count"/> after this one.</summary>
    public Semester FullSemestersLater(int count)
    {
        var at = this;
        while (count > 0)
        {
            at = at.Next;
            if (at.Term != Term.Midyear) count--;
        }
        return at;
    }

    public int CompareTo(Semester other) => Code.CompareTo(other.Code);
}
