namespace Amiki.Domain.Assistant;

/// <summary>A part of your data Amiki can look at or suggest changes to. (The diary is never one.)</summary>
public enum AssistantArea
{
    Tasks,
    Ideas,
    Money,
    Inbox,
    WeeklyNotes,
    Grades,
    /// <summary>Apps and sites used on the PC, from Amy. Only for the owner.</summary>
    Activity,
    /// <summary>What she knows about you ("remember this").</summary>
    Memory,
}
