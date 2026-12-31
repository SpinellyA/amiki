using Amiki.Domain.Grades;

namespace Amiki.Application.Assistant.Tools;

/// <summary>Reads a semester the way tools ask for one: the year the school year starts, and the term.</summary>
public static class SemesterArguments
{
    /// <summary>Null when neither part was given.</summary>
    public static Semester? Semester(this ToolArguments args, string yearKey, string termKey)
    {
        if (args.Number(yearKey) is not { } year && !args.Has(termKey)) return null;
        var semester = new Semester(args.Number(yearKey) ?? 0, Enum.TryParse<Term>(args.Text(termKey), ignoreCase: true, out var term) ? term : 0);
        return semester.IsValid ? semester : throw new ToolException($"Give both '{yearKey}' (like 2026) and '{termKey}' (first, second or midyear).");
    }
}
