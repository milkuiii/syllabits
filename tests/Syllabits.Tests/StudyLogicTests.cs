using Syllabits.Models;
using Syllabits.Services;

namespace Syllabits.Tests;

public sealed class StudyLogicTests
{
    [Theory]
    [InlineData("This is important for the final.", "important", true)]
    [InlineData("The finalized result is different.", "final", false)]
    [InlineData("PAY ATTENTION to this proof.", "pay attention", true)]
    public void Scanner_matches_phrases_on_word_boundaries(string text, string keyword, bool expected)
    {
        var line = new TranscriptLine(Guid.NewGuid(), Guid.NewGuid(), 2, text);
        var matches = new ExamHintScanner().Scan(line, [keyword, keyword.ToUpperInvariant()]);
        Assert.Equal(expected ? 1 : 0, matches.Count);
    }

    [Fact]
    public void Concept_parser_ignores_code_and_urls_and_normalizes_tags()
    {
        const string markdown = "#Cell-Division `#ignored` https://example.test/#url ```\n#code\n``` #Mitosis #细胞";
        var tags = new ConceptTagParser().Parse(markdown);
        Assert.Equal(["cell-division", "mitosis", "细胞"], tags);
    }

    [Fact]
    public void Scheduler_moves_good_new_card_to_tomorrow()
    {
        var now = new DateTimeOffset(2026, 12, 5, 9, 0, 0, TimeSpan.Zero);
        var card = new ReviewScheduler().Schedule(new PracticeCard(), ReviewRating.Good, now);
        Assert.Equal(1, card.IntervalDays);
        Assert.Equal(now.AddDays(1), card.NextReviewAt);
        Assert.Equal(Mastery.NeedsReview, card.Mastery);
    }

    [Theory]
    [InlineData(0, "0:00")]
    [InlineData(65.9, "1:05")]
    [InlineData(3661, "1:01:01")]
    [InlineData(double.PositiveInfinity, "0:00")]
    public void Timestamp_formatter_handles_common_and_invalid_values(double seconds, string expected) => Assert.Equal(expected, TimestampFormatter.Format(seconds));

    [Fact]
    public void Dashboard_stats_aggregate_due_mastered_and_audio()
    {
        var now = DateTimeOffset.UtcNow;
        var sessions = new[] { new Session { AudioDurationSec = 3600 }, new Session { AudioDurationSec = 1800 } };
        var cards = new[] { new PracticeCard { NextReviewAt = now.AddMinutes(-1) }, new PracticeCard { Mastery = Mastery.Mastered, NextReviewAt = now.AddDays(-1) } };
        var stats = new DashboardStatsService().Aggregate(sessions, cards, now);
        Assert.Equal(1, stats.DueToday);
        Assert.Equal(1, stats.Mastered);
        Assert.Equal(1.5, stats.RecordedHours);
    }

    [Fact]
    public void Markdown_renderer_removes_active_content()
    {
        var html = new MarkdownService().RenderSafe("**safe** <script>alert(1)</script> [bad](javascript:alert(1))");
        Assert.Contains("<strong>safe</strong>", html);
        Assert.DoesNotContain("script", html, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("javascript:", html, StringComparison.OrdinalIgnoreCase);
    }
}
