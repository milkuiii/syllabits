using Syllabits.Models;

namespace Syllabits.Services;

public interface IReviewScheduler { PracticeCard Schedule(PracticeCard card, ReviewRating rating, DateTimeOffset now); }

public sealed class ReviewScheduler : IReviewScheduler
{
    public PracticeCard Schedule(PracticeCard card, ReviewRating rating, DateTimeOffset now)
    {
        var ease = Math.Clamp(card.EaseFactor + (rating switch { ReviewRating.Again => -.2, ReviewRating.Hard => -.15, ReviewRating.Easy => .15, _ => 0 }), 1.3, 3.0);
        var interval = rating switch
        {
            ReviewRating.Again => 0,
            ReviewRating.Hard => Math.Max(1, (int)Math.Round(Math.Max(1, card.IntervalDays) * 1.2)),
            ReviewRating.Good => card.IntervalDays switch { <= 0 => 1, 1 => 3, _ => (int)Math.Round(card.IntervalDays * ease) },
            ReviewRating.Easy => card.IntervalDays <= 0 ? 4 : (int)Math.Round(card.IntervalDays * ease * 1.3),
            _ => throw new ArgumentOutOfRangeException(nameof(rating))
        };
        card.EaseFactor = ease;
        card.IntervalDays = interval;
        card.NextReviewAt = rating == ReviewRating.Again ? now.AddMinutes(10) : now.AddDays(interval);
        card.Mastery = interval >= 21 ? Mastery.Mastered : interval >= 3 ? Mastery.Learning : Mastery.NeedsReview;
        return card;
    }
}
