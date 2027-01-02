namespace Amiki.Domain.Activity;

/// <summary>
/// The part of Amy's activity log that leaves the PC, so Amiki can talk about it on any device:
/// names and minutes, never page titles. Each save replaces all of it, so whatever you delete or
/// hide in Amy disappears here too.
/// </summary>
public sealed class SharedActivity : IEntity
{
    /// <summary>There's only ever one; this is its id.</summary>
    public static readonly Guid SingleId = Guid.Parse("ac710170-0000-4000-8000-000000000001");

    /// <summary>How far back it goes, today included.</summary>
    public const int MaxDays = 30;

    /// <summary>Apps and sites per day. The smaller ones are added up as one.</summary>
    public const int MaxItems = 30;

    public const int MaxName = 200;

    public Guid Id { get; init; } = SingleId;

    public List<SharedDay> Days { get; set; } = [];

    public DateTime UpdatedAt { get; set; } = DateTime.Now;

    public string? Validate() =>
        Id != SingleId ? "There's only one shared activity."
        : Days.Count > MaxDays ? $"That's more than {MaxDays} days."
        : Days.Any(d => d.Items.Count > MaxItems + 1) ? "That's too many apps and sites for one day."
        : Days.SelectMany(d => d.Items).Any(i => i.Name.Length is 0 or > MaxName || Math.Min(Math.Min(i.Productive, i.Neutral), Math.Min(i.Brainrot, i.Unsorted)) < 0)
            ? "An app or site has a wrong name or time."
        : null;
}
