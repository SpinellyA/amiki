using Amiki.Domain.Grades;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Amiki.Infrastructure.Data;

/// <summary>Stores a semester as one number that sorts in time order (20261).</summary>
public sealed class SemesterConverter() : ValueConverter<Semester, int>(semester => semester.Code, code => Semester.FromCode(code));
