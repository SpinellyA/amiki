namespace Amiki.Modules.Assistant;

/// <summary>One kind of item a suggested change can be made to.</summary>
public interface IChangeTarget
{
    EntityKind Kind { get; }

    /// <summary>Why the change can't be made now (the item is gone, the time got taken…), or null when it can.</summary>
    string? Problem(EntityChange change);

    /// <summary>Makes it, and returns how to undo it.</summary>
    Action Apply(EntityChange change);
}
