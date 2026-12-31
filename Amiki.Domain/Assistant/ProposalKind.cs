namespace Amiki.Domain.Assistant;

/// <summary>The changes Amiki can suggest. Nothing happens until you confirm.</summary>
public enum ProposalKind
{
    AddTask, LogMoney, AddIdea, CompleteTask, AddInboxNote, Remember, AddWish,
    /// <summary>Anything else: see <see cref="AssistantProposal.Changes"/>.</summary>
    Change,
    PutTowardWish,
    MoveWish,
}
