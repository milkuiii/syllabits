using Syllabits.Models;

namespace Syllabits.Services;

public enum PomodoroPhase { Focus, Break }
public enum PomodoroStatus { Idle, Running, Paused, Complete }

public sealed class PomodoroTimer(TimeProvider clock)
{
    private DateTimeOffset deadline;
    private TimeSpan pausedRemaining;

    public PomodoroPreferences Preferences { get; private set; } = new();
    public PomodoroPhase Phase { get; private set; }
    public PomodoroStatus Status { get; private set; }
    public TimeSpan Remaining { get; private set; } = TimeSpan.FromMinutes(new PomodoroPreferences().FocusMinutes);

    public void SetPreferences(PomodoroPreferences preferences)
    {
        Preferences = preferences.Normalize();
        if (Status == PomodoroStatus.Idle)
            Remaining = Duration;
    }

    public void StartOrResume()
    {
        if (Status is PomodoroStatus.Idle or PomodoroStatus.Paused)
            Start(Status == PomodoroStatus.Paused ? pausedRemaining : Duration);
    }

    public void Pause()
    {
        if (Status != PomodoroStatus.Running)
            return;

        Refresh();
        if (Status != PomodoroStatus.Running)
            return;

        pausedRemaining = Remaining;
        Status = PomodoroStatus.Paused;
    }

    public void Reset()
    {
        Status = PomodoroStatus.Idle;
        Remaining = Duration;
    }

    public void StartNext()
    {
        if (Status != PomodoroStatus.Complete)
            return;

        Phase = Phase == PomodoroPhase.Focus ? PomodoroPhase.Break : PomodoroPhase.Focus;
        Start(Duration);
    }

    public void Refresh()
    {
        if (Status != PomodoroStatus.Running)
            return;

        var timeLeft = deadline - clock.GetUtcNow();
        Remaining = timeLeft > TimeSpan.Zero ? timeLeft : TimeSpan.Zero;
        if (Remaining == TimeSpan.Zero)
            Status = PomodoroStatus.Complete;
    }

    private TimeSpan Duration => TimeSpan.FromMinutes(
        Phase == PomodoroPhase.Focus ? Preferences.FocusMinutes : Preferences.BreakMinutes);

    private void Start(TimeSpan duration)
    {
        deadline = clock.GetUtcNow() + duration;
        Remaining = duration;
        Status = PomodoroStatus.Running;
    }
}
