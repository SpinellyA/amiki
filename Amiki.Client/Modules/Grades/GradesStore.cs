using Amiki.Data;

namespace Amiki.Modules.Grades;

/// <summary>Your subjects and grade goal on this device, kept in sync with the server.</summary>
public sealed class GradesStore(Api api, SyncQueue sync) : IRemoteStore
{
    private const string Path = "subjects";
    private const string GoalPath = "grade-goals";

    private List<Subject> _subjects = [];

    public event Action? Changed;

    public IReadOnlyList<Subject> All => _subjects;

    /// <summary>Null until you set one.</summary>
    public GradeGoal? Goal { get; private set; }

    public GradeOutlook Outlook => new(_subjects, Goal, DateTime.Today);

    public IEnumerable<(string Path, object Data)> Snapshot() =>
        [(Path, _subjects), (GoalPath, Goal is null ? [] : new List<GradeGoal> { Goal })];

    public async Task LoadAsync(CancellationToken ct)
    {
        var subjects = api.GetAllAsync<Subject>(Path, ct);
        var goals = api.GetAllAsync<GradeGoal>(GoalPath, ct);
        _subjects = await subjects;
        Goal = (await goals).FirstOrDefault();
        Changed?.Invoke();
    }

    public void Save(Subject subject)
    {
        var i = _subjects.FindIndex(s => s.Id == subject.Id);
        if (i >= 0) _subjects[i] = subject;
        else _subjects.Add(subject);
        sync.Put(Path, subject.Id, subject);
        Changed?.Invoke();
    }

    public void Remove(Subject subject)
    {
        if (_subjects.RemoveAll(s => s.Id == subject.Id) == 0) return;
        sync.Delete(Path, subject.Id);
        Changed?.Invoke();
    }

    public void SaveGoal(GradeGoal goal)
    {
        Goal = goal;
        sync.Put(GoalPath, goal.Id, goal);
        Changed?.Invoke();
    }

    public void RemoveGoal()
    {
        if (Goal is null) return;
        sync.Delete(GoalPath, Goal.Id);
        Goal = null;
        Changed?.Invoke();
    }
}
