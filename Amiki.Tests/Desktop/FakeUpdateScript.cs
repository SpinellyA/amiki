using Amiki.Desktop.Updates;

namespace Amiki.Tests.Desktop;

/// <summary>An update that ends when the test says so, without building or installing anything.</summary>
public sealed class FakeUpdateScript : IUpdateScript
{
    private readonly TaskCompletionSource<string?> _end = new();

    public int Runs { get; private set; }

    public Task<string?> RunAsync()
    {
        Runs++;
        return _end.Task;
    }

    public void Fail(string problem) => _end.SetResult(problem);
}
