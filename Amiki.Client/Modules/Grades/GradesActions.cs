using MudBlazor;

namespace Amiki.Modules.Grades;

/// <summary>What you can do with subjects and the goal, with the dialogs and "Undo" that go with it.</summary>
public sealed class GradesActions(GradesStore store, IDialogService dialogs, ISnackbar snackbar)
{
    private static readonly DialogOptions Options = new() { MaxWidth = MaxWidth.Small, FullWidth = true, CloseOnEscapeKey = true };

    public async Task EditAsync(Subject subject)
    {
        var parameters = new DialogParameters<SubjectDialog> { { d => d.Subject, subject.Clone() } };
        var dialog = await dialogs.ShowAsync<SubjectDialog>("Edit subject", parameters, Options);
        if (await dialog.Result is { Canceled: false, Data: Subject saved }) store.Save(saved);
    }

    public void DeleteWithUndo(Subject subject)
    {
        store.Remove(subject);
        snackbar.Add($"Removed “{subject.Name}”", Severity.Normal, c =>
        {
            c.Action = "Undo";
            c.ActionColor = Color.Primary;
            c.OnClick = _ =>
            {
                store.Save(subject);
                return Task.CompletedTask;
            };
        });
    }

    public async Task SetGoalAsync()
    {
        var latest = store.All.Where(s => s.Grade is not null).Select(s => s.Semester).DefaultIfEmpty(Semester.On(DateTime.Today)).Max();
        var draft = store.Goal?.Clone() ?? new GradeGoal { LastSemester = latest.FullSemestersLater(3) };
        var parameters = new DialogParameters<GradeGoalDialog> { { d => d.Goal, draft }, { d => d.Latest, latest }, { d => d.Subjects, store.All } };
        var dialog = await dialogs.ShowAsync<GradeGoalDialog>("Your goal", parameters, Options);
        if (await dialog.Result is { Canceled: false, Data: GradeGoal saved }) store.SaveGoal(saved);
    }
}
