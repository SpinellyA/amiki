namespace Amiki.Domain.Activity;

/// <param name="Rough">Worked out from Chrome's history, so only about right.</param>
/// <param name="Items">Most time first.</param>
public sealed record SharedDay(DateOnly Date, bool Rough, IReadOnlyList<SharedItem> Items);
