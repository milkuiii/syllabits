namespace Syllabits.Models;

public sealed record PomodoroPreferences(int FocusMinutes = 25, int BreakMinutes = 5, bool Hidden = false)
{
    public const int MinMinutes = 1;
    public const int MaxMinutes = 180;

    public static bool IsValidDuration(int minutes) => minutes is >= MinMinutes and <= MaxMinutes;

    public PomodoroPreferences Normalize()
    {
        var defaults = new PomodoroPreferences();
        return this with
        {
            FocusMinutes = IsValidDuration(FocusMinutes) ? FocusMinutes : defaults.FocusMinutes,
            BreakMinutes = IsValidDuration(BreakMinutes) ? BreakMinutes : defaults.BreakMinutes
        };
    }
}
