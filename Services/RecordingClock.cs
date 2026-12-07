namespace Syllabits.Services;

// Samples are monotonic seconds supplied by the browser, relative to the recorder's start.
public sealed class RecordingClock
{
    private double segmentStart;
    private double completedSeconds;
    private bool running;

    public void Start()
    {
        segmentStart = 0;
        completedSeconds = 0;
        running = true;
    }

    public double ElapsedAt(double sample) =>
        completedSeconds + (running ? Math.Max(0, sample - segmentStart) : 0);

    public void Pause(double sample)
    {
        completedSeconds = ElapsedAt(sample);
        running = false;
    }

    public void Resume(double sample)
    {
        segmentStart = sample;
        running = true;
    }

    public void Stop(double sample) => Pause(sample);

    private const double RecognitionLatencySeconds = 0.4;

    public static double EstimatePhraseStart(double firstResultSeconds) =>
        Math.Max(0, firstResultSeconds - RecognitionLatencySeconds);
}
