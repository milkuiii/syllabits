using Syllabits.Models;

namespace Syllabits.Services;

public sealed class SessionState
{
    public Session? Current { get; private set; }
    public double ElapsedSeconds { get; private set; }
    public event Action? Changed;
    public void SetSession(Session? session) { Current = session; Changed?.Invoke(); }
    public void SetElapsed(double seconds) { ElapsedSeconds = Math.Max(0, seconds); Changed?.Invoke(); }
}
