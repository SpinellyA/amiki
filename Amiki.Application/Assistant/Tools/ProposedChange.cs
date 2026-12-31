using Amiki.Domain;
using Amiki.Domain.Assistant;

namespace Amiki.Application.Assistant.Tools;

/// <summary>Turns added, edited and removed items into a card, after checking each one could really be saved.</summary>
public static class ProposedChange
{
    /// <param name="says">The line on the card.</param>
    public static AssistantProposal Add<T>(EntityKind kind, T item, string says) where T : class, IEntity => Card(says, [Added(kind, item)]);

    public static AssistantProposal Edit<T>(EntityKind kind, T before, T after, string says) where T : class, IEntity => Card(says, [Edited(kind, before, after)]);

    public static AssistantProposal Remove(EntityKind kind, Guid id, string says) => Card(says, [EntityChange.Remove(kind, id)]);

    public static AssistantProposal Card(string says, IReadOnlyList<EntityChange> changes) =>
        new(Guid.NewGuid(), ProposalKind.Change, says, Changes: changes);

    public static EntityChange Added<T>(EntityKind kind, T item) where T : class, IEntity => EntityChange.Add(kind, Checked(item));

    public static EntityChange Edited<T>(EntityKind kind, T before, T after) where T : class, IEntity =>
        EntityChange.Edit(kind, before, Checked(after)) ?? throw new ToolException("It's already like that; there's nothing to change.");

    private static T Checked<T>(T item) where T : IEntity => item.Validate() is { } problem ? throw new ToolException(problem) : item;
}
