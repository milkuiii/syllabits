using Syllabits.Models;

namespace Syllabits.Services;

public static class TimestampFormatter
{
    public static string Format(double seconds)
    {
        var value = TimeSpan.FromSeconds(Math.Max(0, double.IsFinite(seconds) ? Math.Floor(seconds) : 0));
        return value.TotalHours >= 1 ? $"{(int)value.TotalHours}:{value.Minutes:00}:{value.Seconds:00}" : $"{value.Minutes}:{value.Seconds:00}";
    }
}

public sealed record DashboardStats(int DueToday, int Mastered, double RecordedHours);
public interface IDashboardStatsService { DashboardStats Aggregate(IEnumerable<Session> sessions, IEnumerable<PracticeCard> cards, DateTimeOffset now); }

public sealed class DashboardStatsService : IDashboardStatsService
{
    public DashboardStats Aggregate(IEnumerable<Session> sessions, IEnumerable<PracticeCard> cards, DateTimeOffset now)
    {
        var cardList = cards.ToArray();
        return new(cardList.Count(card => card.NextReviewAt <= now && card.Mastery != Mastery.Mastered), cardList.Count(card => card.Mastery == Mastery.Mastered), sessions.Sum(session => session.AudioDurationSec) / 3600d);
    }
}
