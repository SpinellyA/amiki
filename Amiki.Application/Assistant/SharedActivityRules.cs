using Amiki.Application.Data;
using Amiki.Application.Entities;
using Amiki.Application.People;
using Amiki.Domain.Activity;
using Microsoft.EntityFrameworkCore;

namespace Amiki.Application.Assistant;

/// <summary>Only the owner has Amy, and nothing is stored while Amiki may not see activity.</summary>
public sealed class SharedActivityRules(IAmikiDb db, ICurrentUser user) : EntityRules<SharedActivity>
{
    public override async Task<string?> CheckAsync(SharedActivity incoming, CancellationToken ct) =>
        !user.IsOwner ? "Only the owner can share activity."
        : await db.AssistantSettings.AnyAsync(s => !s.SeeActivity, ct) ? "Activity is switched off in Amiki's settings."
        : null;
}
