using Syllabits.Models;
using Syllabits.Services;

namespace Syllabits.Tests;

public sealed class PomodoroTimerTests
{
    private readonly PomodoroTestClock clock = new();

    [Fact]
    public void Defaults_to_an_idle_focus_interval()
    {
        var timer = new PomodoroTimer(clock);

        Assert.Equal(new(25, 5, false), timer.Preferences);
        Assert.Equal(PomodoroPhase.Focus, timer.Phase);
        Assert.Equal(PomodoroStatus.Idle, timer.Status);
        Assert.Equal(TimeSpan.FromMinutes(25), timer.Remaining);
    }

    [Fact]
    public void Repeated_start_keeps_the_deadline_and_pause_preserves_fractional_time()
    {
        var timer = new PomodoroTimer(clock);
        timer.SetPreferences(new(1, 2));
        timer.StartOrResume();
        clock.Advance(TimeSpan.FromSeconds(12.5));
        timer.StartOrResume();
        timer.Pause();
        clock.Advance(TimeSpan.FromMinutes(10));
        timer.Pause();
        timer.Refresh();

        Assert.Equal(PomodoroStatus.Paused, timer.Status);
        Assert.Equal(TimeSpan.FromSeconds(47.5), timer.Remaining);

        timer.StartOrResume();
        clock.Advance(TimeSpan.FromSeconds(47.5) - TimeSpan.FromTicks(1));
        timer.Refresh();
        Assert.Equal(PomodoroStatus.Running, timer.Status);
        Assert.Equal(TimeSpan.FromTicks(1), timer.Remaining);

        clock.Advance(TimeSpan.FromTicks(1));
        timer.Refresh();
        Assert.Equal(PomodoroStatus.Complete, timer.Status);
        Assert.Equal(TimeSpan.Zero, timer.Remaining);
    }

    [Fact]
    public void A_late_refresh_completes_an_interval_and_next_intervals_require_user_action()
    {
        var timer = new PomodoroTimer(clock);
        timer.SetPreferences(new(1, 2));
        timer.StartNext();
        Assert.Equal(PomodoroStatus.Idle, timer.Status);
        timer.StartOrResume();

        clock.Advance(TimeSpan.FromHours(1));
        timer.Pause();
        timer.Refresh();
        timer.StartOrResume();
        Assert.Equal(PomodoroStatus.Complete, timer.Status);
        Assert.Equal(PomodoroPhase.Focus, timer.Phase);
        Assert.Equal(TimeSpan.Zero, timer.Remaining);

        timer.StartNext();
        timer.StartNext();
        Assert.Equal(PomodoroPhase.Break, timer.Phase);
        Assert.Equal(TimeSpan.FromMinutes(2), timer.Remaining);
        clock.Advance(TimeSpan.FromMinutes(2));
        timer.Refresh();
        Assert.Equal(PomodoroStatus.Complete, timer.Status);

        timer.StartNext();
        Assert.Equal(PomodoroPhase.Focus, timer.Phase);
        Assert.Equal(PomodoroStatus.Running, timer.Status);
        Assert.Equal(TimeSpan.FromMinutes(1), timer.Remaining);
    }

    [Fact]
    public void Changes_apply_to_the_next_interval_or_reset_without_changing_an_active_deadline()
    {
        var timer = new PomodoroTimer(clock);
        timer.SetPreferences(new(1, 2));
        timer.StartOrResume();
        clock.Advance(TimeSpan.FromSeconds(20));
        timer.SetPreferences(new(3, 4, Hidden: true));
        timer.Pause();
        timer.SetPreferences(new(5, 6, Hidden: false));
        Assert.Equal(TimeSpan.FromSeconds(40), timer.Remaining);

        timer.StartOrResume();
        clock.Advance(TimeSpan.FromSeconds(40));
        timer.Refresh();
        Assert.Equal(PomodoroStatus.Complete, timer.Status);
        timer.StartNext();
        Assert.Equal(TimeSpan.FromMinutes(6), timer.Remaining);

        timer.SetPreferences(new(7, 8));
        timer.Reset();
        clock.Advance(TimeSpan.FromHours(1));
        timer.Refresh();
        Assert.Equal(PomodoroStatus.Idle, timer.Status);
        Assert.Equal(PomodoroPhase.Break, timer.Phase);
        Assert.Equal(TimeSpan.FromMinutes(8), timer.Remaining);
    }

    [Theory]
    [InlineData(1, 180, 1, 180)]
    [InlineData(180, 1, 180, 1)]
    [InlineData(0, 181, 25, 5)]
    [InlineData(42, int.MinValue, 42, 5)]
    [InlineData(int.MaxValue, 42, 25, 42)]
    public void Stored_durations_are_validated_independently(int focus, int rest, int expectedFocus, int expectedBreak)
    {
        var timer = new PomodoroTimer(clock);
        timer.SetPreferences(new(focus, rest, Hidden: true));

        Assert.Equal(new(expectedFocus, expectedBreak, true), timer.Preferences);
        Assert.Equal(TimeSpan.FromMinutes(expectedFocus), timer.Remaining);
    }
}

internal sealed class PomodoroTestClock : TimeProvider
{
    private long ticks = DateTimeOffset.UnixEpoch.Ticks;

    public override DateTimeOffset GetUtcNow() => new(Interlocked.Read(ref ticks), TimeSpan.Zero);
    public void Advance(TimeSpan duration) => Interlocked.Add(ref ticks, duration.Ticks);
}
