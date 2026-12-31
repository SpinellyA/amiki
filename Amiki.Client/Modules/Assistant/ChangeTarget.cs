namespace Amiki.Modules.Assistant;

/// <summary>Makes suggested changes through a module's own store, exactly like your taps do.</summary>
/// <param name="check">A rule beyond the item's own, like time blocks not overlapping.</param>
public sealed class ChangeTarget<T>(EntityKind kind, Func<IEnumerable<T>> all, Action<T> save, Action<T> remove, Func<T, string?>? check = null) : IChangeTarget
    where T : class, IEntity
{
    public EntityKind Kind => kind;

    public string? Problem(EntityChange change)
    {
        var current = Current(change);
        if (current is null && !change.IsNew) return "That isn't there any more.";
        if (change.Values is null) return null;
        var after = change.ApplyTo(current);
        return after.Validate() ?? check?.Invoke(after);
    }

    public Action Apply(EntityChange change)
    {
        // A copy: stores and pages may change the object they hold.
        var before = Current(change) is { } current ? new EntityChange(kind, change.Id, []).ApplyTo(current) : null;
        if (change.Values is null)
        {
            remove(before!);
            return () => save(before!);
        }
        var after = change.ApplyTo(before);
        save(after);
        return () =>
        {
            if (before is null) remove(after);
            else save(before);
        };
    }

    private T? Current(EntityChange change) => all().FirstOrDefault(i => i.Id == change.Id);
}
