using Amiki.Modules.Clock;
using Amiki.Modules.Finance;
using Amiki.Modules.Grades;
using Amiki.Modules.Ideas;
using Amiki.Modules.Inbox;
using Amiki.Modules.Review;
using Amiki.Modules.Tasks;
using Amiki.Modules.Wishlist;

namespace Amiki.Modules.Assistant;

/// <summary>Everything Amiki can suggest changing, and the store each kind lives in.</summary>
public sealed class ChangeTargets(
    TaskStore tasks, ClockStore clock, IdeaStore ideas, InboxStore inbox, FinanceStore money, BudgetStore budgets, PlanStore plans,
    WishlistStore wishlist, WeeklyNoteStore notes, GradesStore grades)
{
    private readonly IReadOnlyList<IChangeTarget> _targets =
    [
        new ChangeTarget<TaskItem>(EntityKind.Task, () => tasks.All, tasks.Upsert, tasks.Delete),
        new ChangeTarget<TimeBlock>(EntityKind.TimeBlock, () => clock.All, clock.Save, clock.Remove,
            block => clock.PlanFor(block.Day).ClashWith(block) is { } clash ? $"That time is taken by “{clash.Label}” now." : null),
        new ChangeTarget<Idea>(EntityKind.Idea, () => ideas.All, ideas.Upsert, ideas.Remove),
        new ChangeTarget<InboxItem>(EntityKind.InboxNote, () => inbox.All, inbox.Restore, inbox.Remove),
        new ChangeTarget<Transaction>(EntityKind.Transaction, () => money.All, money.Upsert, money.Remove),
        new ChangeTarget<Transfer>(EntityKind.Transfer, () => money.Transfers, money.Move, money.RemoveTransfer),
        new ChangeTarget<Budget>(EntityKind.Budget, () => budgets.All, budgets.Save, budgets.Remove),
        new ChangeTarget<Plan>(EntityKind.Plan, () => plans.All, plans.Restore, plans.Delete),
        new ChangeTarget<WishItem>(EntityKind.Wish, () => wishlist.All, wishlist.Upsert, wishlist.Remove),
        new ChangeTarget<WeeklyNote>(EntityKind.WeeklyNote, () => notes.All, notes.Save, notes.Remove),
        new ChangeTarget<Subject>(EntityKind.Subject, () => grades.All, grades.Save, grades.Remove),
        new ChangeTarget<GradeGoal>(EntityKind.GradeGoal, () => grades.Goal is { } goal ? [goal] : [], grades.SaveGoal, _ => grades.RemoveGoal()),
    ];

    public IChangeTarget For(EntityKind kind) => _targets.First(t => t.Kind == kind);
}
