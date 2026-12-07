using Bunit;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.JSInterop;
using Syllabits.Components;
using Syllabits.Models;
using Syllabits.Services;

namespace Syllabits.Tests;

public sealed class PomodoroWidgetTests
{
    [Fact]
    public async Task Hidden_timer_keeps_running_and_announces_completion_once()
    {
        await using var context = new WidgetContext();
        context.Storage.Setup<PomodoroPreferences?>("getSetting", "pomodoro").SetResult(new(1, 2));
        var saves = context.Storage.SetupVoid("putSetting", call => Equals(call.Arguments[0], "pomodoro")).SetVoidResult();
        var widget = context.Render<PomodoroWidget>();

        Assert.Equal("01:00", widget.Find("[role=timer]").TextContent);
        await ClickAsync(widget, "Start");
        await ClickAsync(widget, "Hide");
        Assert.True(widget.Find("#pomodoro-controls").HasAttribute("hidden"));
        Assert.Equal("false", widget.Find("[aria-label='Show Pomodoro timer']").GetAttribute("aria-expanded"));

        context.Clock.Advance(TimeSpan.FromSeconds(85));
        await widget.InvokeAsync(widget.Instance.RefreshPomodoro);
        await widget.InvokeAsync(widget.Instance.RefreshPomodoro);
        Assert.Equal("Focus interval complete.", widget.Find("[role=status]").TextContent);
        Assert.Single(widget.FindAll("[role=status]"), element => element.TextContent == "Focus interval complete.");

        await ClickAsync(widget, "Show");
        Assert.False(widget.Find("#pomodoro-controls").HasAttribute("hidden"));
        Assert.Equal("true", widget.Find("[aria-label='Hide Pomodoro timer']").GetAttribute("aria-expanded"));
        Assert.Equal("00:00", widget.Find("[role=timer]").TextContent);
        await ClickAsync(widget, "Start break");
        Assert.Equal("02:00", widget.Find("[role=timer]").TextContent);
        Assert.Equal("", widget.Find("[role=status]").TextContent);
        Assert.Equal([true, false], saves.Invocations.Select(call => Assert.IsType<PomodoroPreferences>(call.Arguments[1]).Hidden));
    }

    [Theory]
    [InlineData("")]
    [InlineData("0")]
    [InlineData("-1")]
    [InlineData("181")]
    [InlineData("1.5")]
    [InlineData("ten")]
    public async Task Invalid_durations_do_not_change_preferences(string invalid)
    {
        await using var context = new WidgetContext();
        context.Storage.Setup<PomodoroPreferences?>("getSetting", "pomodoro").SetResult(null);
        var widget = context.Render<PomodoroWidget>();

        await ClickAsync(widget, "Durations");
        widget.Find("#pomodoro-durations input").Change(invalid);
        widget.Find("#pomodoro-durations").Submit();

        Assert.Equal("true", widget.Find("#pomodoro-durations input").GetAttribute("aria-invalid"));
        Assert.Contains("Enter whole minutes", widget.Find("#pomodoro-duration-help").TextContent);
        Assert.Equal("25:00", widget.Find("[role=timer]").TextContent);
        Assert.Empty(context.Storage.Invocations["putSetting"]);
    }

    [Fact]
    public async Task Valid_durations_apply_and_storage_errors_leave_the_timer_usable()
    {
        await using var context = new WidgetContext();
        context.Storage.Setup<PomodoroPreferences?>("getSetting", "pomodoro").SetResult(null);
        context.Storage.SetupVoid("putSetting", "pomodoro", new PomodoroPreferences(2, 180))
            .SetException(new JSException("Storage unavailable"));
        var widget = context.Render<PomodoroWidget>();

        await ClickAsync(widget, "Durations");
        widget.FindAll("#pomodoro-durations input")[0].Change("2");
        widget.FindAll("#pomodoro-durations input")[1].Change("180");
        widget.Find("#pomodoro-durations").Submit();
        Assert.Contains("Could not save Pomodoro preferences.", widget.Markup);
        Assert.Equal("02:00", widget.Find("[role=timer]").TextContent);

        await ClickAsync(widget, "Start");
        context.Clock.Advance(TimeSpan.FromSeconds(10));
        await ClickAsync(widget, "Pause");
        context.Clock.Advance(TimeSpan.FromMinutes(5));
        Assert.Equal("01:50", widget.Find("[role=timer]").TextContent);
        await ClickAsync(widget, "Resume");
        await ClickAsync(widget, "Reset");
        Assert.Equal("02:00", widget.Find("[role=timer]").TextContent);
    }

    [Fact]
    public async Task Restores_collapsed_preferences_and_removes_the_visibility_listener_on_dispose()
    {
        await using var context = new WidgetContext();
        context.Storage.Setup<PomodoroPreferences?>("getSetting", "pomodoro").SetResult(new(37, 8, true));
        var widget = context.Render<PomodoroWidget>();
        Assert.True(widget.Find("#pomodoro-controls").HasAttribute("hidden"));
        Assert.Equal("37:00", widget.Find("[role=timer]").TextContent);

        await context.DisposeComponentsAsync();

        Assert.Single(context.VisibilityObserver.Invocations["dispose"]);
    }

    [Fact]
    public async Task Malformed_saved_preferences_fall_back_to_defaults()
    {
        await using var context = new WidgetContext();
        context.Storage.Setup<PomodoroPreferences?>("getSetting", "pomodoro")
            .SetException(new System.Text.Json.JsonException("Invalid preference type"));
        var widget = context.Render<PomodoroWidget>();

        Assert.Equal("25:00", widget.Find("[role=timer]").TextContent);
        Assert.Contains("Could not load Pomodoro preferences.", widget.Markup);
    }

    private static Task ClickAsync(IRenderedComponent<PomodoroWidget> widget, string label) =>
        widget.FindAll("button").Single(button => button.TextContent == label).ClickAsync(new MouseEventArgs());

    private sealed class WidgetContext : BunitContext
    {
        public PomodoroTestClock Clock { get; } = new();
        public BunitJSModuleInterop Storage { get; }
        public BunitJSModuleInterop VisibilityObserver { get; }

        public WidgetContext()
        {
            Services.AddSingleton<TimeProvider>(Clock);
            Services.AddScoped<PomodoroTimer>();
            Services.AddScoped<IStorageService, StorageService>();
            Storage = JSInterop.SetupModule("./js/storage.js");
            var widgetModule = JSInterop.SetupModule("./js/pomodoro.js");
            VisibilityObserver = widgetModule.SetupModule("observeVisibility", _ => true);
            VisibilityObserver.SetupVoid("dispose").SetVoidResult();
        }
    }
}
