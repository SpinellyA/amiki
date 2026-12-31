using Amiki.Modules.Assistant;

namespace Amiki.Tests.Assistant;

public class ChangeTargetTests
{
    private readonly List<TaskItem> _tasks = [new() { Title = "Lab 3", Notes = "mine" }];
    private readonly ChangeTarget<TaskItem> _target;

    public ChangeTargetTests() => _target = new(EntityKind.Task, () => _tasks, Save, t => _tasks.RemoveAll(x => x.Id == t.Id), t => t.Title == "taken" ? "Taken." : null);

    [Fact]
    public void Every_change_can_be_undone()
    {
        var lab = _tasks[0];
        var renamed = lab.Clone();
        renamed.Title = "Lab 4";

        var undoEdit = _target.Apply(EntityChange.Edit(EntityKind.Task, lab, renamed)!);
        Assert.Equal(("Lab 4", "mine"), (_tasks[0].Title, _tasks[0].Notes));
        undoEdit();
        Assert.Equal("Lab 3", _tasks[0].Title);

        var undoAdd = _target.Apply(EntityChange.Add(EntityKind.Task, new TaskItem { Title = "New" }));
        Assert.Equal(2, _tasks.Count);
        undoAdd();
        Assert.Equal("Lab 3", Assert.Single(_tasks).Title);

        var undoRemove = _target.Apply(EntityChange.Remove(EntityKind.Task, lab.Id));
        Assert.Empty(_tasks);
        undoRemove();
        Assert.Equal((lab.Id, "mine"), (_tasks[0].Id, _tasks[0].Notes));
    }

    [Fact]
    public void Its_checked_again_when_you_say_yes()
    {
        var lab = _tasks[0];
        var after = lab.Clone();
        after.Title = "taken";
        Assert.Equal("Taken.", _target.Problem(EntityChange.Edit(EntityKind.Task, lab, after)!));
        after.Title = "";
        Assert.NotNull(_target.Problem(EntityChange.Edit(EntityKind.Task, lab, after)!));

        var remove = EntityChange.Remove(EntityKind.Task, lab.Id);
        Assert.Null(_target.Problem(remove));
        _tasks.Clear();
        Assert.NotNull(_target.Problem(remove));
    }

    private void Save(TaskItem task)
    {
        var i = _tasks.FindIndex(t => t.Id == task.Id);
        if (i >= 0) _tasks[i] = task;
        else _tasks.Add(task);
    }
}
