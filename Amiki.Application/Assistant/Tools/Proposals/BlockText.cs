using System.Globalization;
using Amiki.Domain.Clock;

namespace Amiki.Application.Assistant.Tools.Proposals;

/// <summary>A time block in words: "Lab 3, 2:00 PM to 3:30 PM".</summary>
public static class BlockText
{
    public static string Of(TimeBlock block) => $"{block.Label}, {Time(block.Starts)} to {Time(block.Ends)}";

    private static string Time(DateTime at) => at.ToString("h:mm tt", CultureInfo.InvariantCulture);
}
