namespace Amiki.Domain.Activity;

/// <summary>Minutes in one app or on one site on one day, split by what you sorted them as.</summary>
public sealed record SharedItem(string Name, int Productive, int Neutral, int Brainrot, int Unsorted)
{
    public int Total => Productive + Neutral + Brainrot + Unsorted;
}
