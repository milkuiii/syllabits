using Bunit;
using Microsoft.Extensions.DependencyInjection;
using Syllabits.Components;
using Syllabits.Layout;
using Syllabits.Models;
using Syllabits.Pages;
using Syllabits.Services;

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
    public async Task Review_shows_rescheduled_cards_only_in_all_cards()
    {
        await using var reviewContext = new BunitContext();
        var now = DateTimeOffset.UtcNow;
        var due = new PracticeCard { Question = "Due card", Answer = "Due answer", NextReviewAt = now.AddDays(-2) };
        var stillDue = new PracticeCard { Question = "Still due", Answer = "Hidden answer", NextReviewAt = now.AddDays(-1) };
        var upcoming = new PracticeCard { Question = "Upcoming card", NextReviewAt = now.AddDays(5) };
        var mastered = new PracticeCard { Question = "Mastered card", Mastery = Mastery.Mastered, NextReviewAt = now.AddDays(-3) };
        reviewContext.Services.AddScoped<IStorageService, StorageService>();
        reviewContext.Services.AddScoped<IReviewScheduler, ReviewScheduler>();
        var storage = reviewContext.JSInterop.SetupModule("./js/storage.js");
        storage.Setup<PracticeCard[]>("all", "cards").SetResult([upcoming, stillDue, mastered, due]);
        var save = storage.SetupVoid("put", "cards", due).SetVoidResult();

        var cut = reviewContext.Render<ReviewCards>();

        Assert.Equal("true", cut.Find("#review-due-tab").GetAttribute("aria-selected"));
        Assert.Equal(new[] { "Due card", "Still due" }, cut.FindAll("article h3").Select(x => x.TextContent));
        cut.Find("article button").Click();
        cut.FindAll("article button").Single(x => x.TextContent == "Good").Click();
        Assert.Single(save.Invocations);
        Assert.Equal("Still due", cut.Find("article h3").TextContent);
        Assert.Equal("Reveal", cut.Find("article button").TextContent);

        cut.Find("#review-all-tab").Click();
        Assert.Equal("true", cut.Find("#review-all-tab").GetAttribute("aria-selected"));
        Assert.Equal("review-all-tab", cut.Find("[role=tabpanel]").GetAttribute("aria-labelledby"));
        Assert.Equal(new[] { "Mastered card", "Still due", "Due card", "Upcoming card" },
            cut.FindAll("article h3").Select(x => x.TextContent));

        cut.Find("#review-due-tab").Click();
        Assert.Equal("Still due", cut.Find("article h3").TextContent);
    }

    [Fact]
    public void Sidebar_marks_dashboard_active_at_root()
    {
        var cut = context.Render<Sidebar>();
        Assert.Contains("font-semibold", cut.Find("nav a").ClassList);
    }

    public void Dispose() => context.Dispose();
}
