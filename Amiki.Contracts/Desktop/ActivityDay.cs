namespace Amiki.Contracts.Desktop;

/// <param name="Rough">Worked out from Chrome's history, from before Amy was counting: no apps, and only about right.</param>
public sealed record ActivityDay(DateOnly Date, ActivityTime Time, bool Rough);
