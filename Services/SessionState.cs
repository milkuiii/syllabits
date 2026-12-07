using Syllabits.Models;

namespace Syllabits.Services;

public sealed class SessionState
{
    public Session? Current { get; private set; }
    private readonly RecordingClock recordingClock = new();
    private double playbackSeconds;
    private double recordingSample;

    public bool IsRecording { get; private set; }
    public double ElapsedSeconds => IsRecording ? recordingClock.ElapsedAt(recordingSample) : playbackSeconds;
    public event Action? Changed;
    public void SetSession(Session? session) { Current = session; Changed?.Invoke(); }
    public void SetElapsed(double seconds)
    {
        if (IsRecording) return;
        playbackSeconds = Math.Max(0, seconds);
        Changed?.Invoke();
    }

    public void StartRecording()
    {
        recordingClock.Start();
        recordingSample = 0;
        IsRecording = true;
        Changed?.Invoke();
    }

    public void SetRecordingSample(double seconds)
    {
        if (!IsRecording || seconds <= recordingSample) return;
        recordingSample = seconds;
        Changed?.Invoke();
    }

    public void StopRecording()
    {
        recordingClock.Stop(recordingSample);
        IsRecording = false;
        SetElapsed(0);
    }
}
