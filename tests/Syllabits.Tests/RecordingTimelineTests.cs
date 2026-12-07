using Syllabits.Models;
using Syllabits.Services;

namespace Syllabits.Tests;

public sealed class RecordingTimelineTests
{
    [Fact]
    public void Clock_uses_samples_excluding_paused_time_and_freezes_on_stop()
    {
        var clock = new RecordingClock();
        clock.Start();
        Assert.Equal(0, clock.ElapsedAt(0));
        Assert.Equal(5, clock.ElapsedAt(5));
        clock.Pause(6);
        Assert.Equal(6, clock.ElapsedAt(22));
        clock.Resume(22);
        Assert.Equal(9, clock.ElapsedAt(25));
        clock.Stop(27);
        Assert.Equal(11, clock.ElapsedAt(60));
        clock.Start();
        Assert.Equal(0, clock.ElapsedAt(0));
    }

    [Fact]
    public void Session_elapsed_uses_the_active_timeline()
    {
        var state = new SessionState();
        state.SetElapsed(40);
        Assert.Equal(40, state.ElapsedSeconds);

        state.StartRecording();
        Assert.Equal(0, state.ElapsedSeconds);
        state.SetRecordingSample(4.25);
        state.SetElapsed(41);
        state.SetRecordingSample(3);
        Assert.Equal(4.25, state.ElapsedSeconds);

        state.StopRecording();
        Assert.Equal(0, state.ElapsedSeconds);
        state.SetRecordingSample(8);
        state.SetElapsed(2);
        Assert.Equal(2, state.ElapsedSeconds);
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(0.3, 0)]
    [InlineData(6.5, 6.1)]
    public void Phrase_start_offsets_recognition_latency_and_clamps_to_zero(double firstResult, double expected) =>
        Assert.Equal(expected, RecordingClock.EstimatePhraseStart(firstResult), precision: 6);

    [Fact]
    public void Exam_hint_preserves_the_transcript_timestamp()
    {
        var line = new TranscriptLine(Guid.NewGuid(), Guid.NewGuid(), 16.375, "This is important.");
        var hint = Assert.Single(new ExamHintScanner().Scan(line, ["important"]));
        Assert.Equal(line.StartSec, hint.TimestampSec);
    }
}
