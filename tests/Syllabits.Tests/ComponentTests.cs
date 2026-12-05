using Bunit;
using Syllabits.Components;
using Syllabits.Layout;
using Syllabits.Models;

namespace Syllabits.Tests;

public sealed class ComponentTests : IDisposable
{
    private readonly BunitContext context = new();

    [Fact]
    public void Stat_card_renders_value_label_and_featured_state()
    {
        var cut = context.Render<StatCard>(parameters => parameters.Add(x => x.Value, "7").Add(x => x.Label, "Cards due today").Add(x => x.Featured, true));
        Assert.Equal("7", cut.Find("strong").TextContent);
        Assert.Contains("Cards due today", cut.Markup);
        Assert.Contains("ring-brand-600", cut.Find("a").ClassList);
    }

    [Fact]
    public void Timestamp_badge_emits_seek_time()
    {
        double? sought = null;
        var cut = context.Render<TimestampBadge>(parameters => parameters.Add(x => x.Seconds, 65).Add(x => x.OnSeek, value => sought = value));
        cut.Find("button").Click();
        Assert.Equal(65, sought);
        Assert.Contains("1:05", cut.Markup);
    }

    [Fact]
    public void Practice_card_reveals_answer_and_emits_rating()
    {
        ReviewRating? rating = null;
        var card = new PracticeCard { Question = "Q?", Answer = "A!" };
        var cut = context.Render<PracticeCardView>(parameters => parameters.Add(x => x.Card, card).Add(x => x.OnRate, value => rating = value.Rating));
        cut.Find("button").Click();
        Assert.Contains("A!", cut.Markup);
        cut.FindAll("button").Single(x => x.TextContent == "Good").Click();
        Assert.Equal(ReviewRating.Good, rating);
    }

    [Fact]
    public void Sidebar_marks_dashboard_active_at_root()
    {
        var cut = context.Render<Sidebar>();
        Assert.Contains("font-semibold", cut.Find("nav a").ClassList);
    }

    public void Dispose() => context.Dispose();
}
