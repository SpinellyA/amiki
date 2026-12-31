namespace Amiki.Tests.Assistant;

public class EntityChangeTests
{
    [Fact]
    public void An_edit_only_holds_what_changed_so_later_edits_of_yours_stay()
    {
        var before = new TaskItem { Title = "Lab 3", Due = new DateTime(2027, 1, 4), Notes = "old" };
        var after = before.Clone();
        after.Due = new DateTime(2027, 1, 6);
        var change = EntityChange.Edit(EntityKind.Task, before, after)!;

        before.Notes = "typed since";
        var done = change.ApplyTo(before);

        Assert.Equal((new DateTime(2027, 1, 6), "typed since", "Lab 3"), (done.Due!.Value, done.Notes, done.Title));
        Assert.Equal(new DateTime(2027, 1, 4), before.Due);
        Assert.Null(EntityChange.Edit(EntityKind.Task, before, before.Clone()));
    }

    [Fact]
    public void Clearing_a_field_is_a_change_too()
    {
        var before = new TaskItem { Title = "Someday", Due = new DateTime(2027, 1, 4) };
        var after = before.Clone();
        after.Due = null;
        Assert.Null(EntityChange.Edit(EntityKind.Task, before, after)!.ApplyTo(before).Due);
    }

    [Fact]
    public void A_card_survives_being_sent_and_saved()
    {
        var json = AmikiJson.Create();
        var goal = new GradeGoal { TotalUnits = 150, LastSemester = new Semester(2027, Term.Second), EarlierAverage = 1.5123m, EarlierUnits = 90, EarlierThrough = new Semester(2026, Term.First) };
        var card = new AssistantProposal(Guid.NewGuid(), ProposalKind.Change, "Set it", Changes: [EntityChange.Add(EntityKind.GradeGoal, goal)]);

        var back = System.Text.Json.JsonSerializer.Deserialize<AssistantProposal>(System.Text.Json.JsonSerializer.Serialize(card, json), json)!;
        var saved = back.Changes![0].ApplyTo<GradeGoal>(null);

        Assert.Equal("Set it", back.Describe());
        Assert.Equal((1.5123m, goal.LastSemester, goal.EarlierThrough), (saved.EarlierAverage, saved.LastSemester, saved.EarlierThrough));
        Assert.Null(saved.Validate());
    }
}
