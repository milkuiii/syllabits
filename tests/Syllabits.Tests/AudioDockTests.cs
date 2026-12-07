using Bunit;
using Microsoft.Extensions.DependencyInjection;
using Syllabits.Components;
using Syllabits.Models;
using Syllabits.Services;

namespace Syllabits.Tests;

public sealed class AudioDockTests
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Dock_uses_recording_time_until_playback_resumes(bool speechSupported)
    {
        await using var context = new BunitContext();
        context.Services.AddScoped<SessionState>();
        context.Services.AddScoped<IAudioService, AudioService>();
        context.Services.AddScoped<ISpeechService, SpeechService>();
        var audio = context.JSInterop.SetupModule("./js/audio.js");
        audio.SetupVoid("initialize", _ => true).SetVoidResult();
        audio.SetupVoid("startRecording", _ => true).SetVoidResult();
        audio.Setup<double>("getRecordingElapsedSeconds", _ => true).SetResult(17.25);
        audio.Setup<AudioAsset?>("stopRecording", _ => true).SetResult(new AudioAsset("audio", 20, "audio/webm"));
        audio.SetupVoid("dispose", _ => true).SetVoidResult();
        var speech = context.JSInterop.SetupModule("./js/speech.js");
        speech.Setup<bool>("start", _ => true).SetResult(speechSupported);
        speech.SetupVoid("stop").SetVoidResult();
        speech.SetupVoid("cancelFile", _ => true).SetVoidResult();

        TranscriptLine? line = null;
        var cut = context.Render<AudioDock>(parameters => parameters
            .Add(x => x.Session, new Session())
            .Add(x => x.TranscriptFinalized, value => line = value));
        string ElapsedText() => cut.Find("[aria-label='Elapsed time']").TextContent;
        Task ClickAsync(string text) => cut.FindAll("button").Single(x => x.TextContent == text).ClickAsync(new());

        await cut.InvokeAsync(() => cut.Instance.AudioTimeChanged(35, 50, true));
        Assert.Equal("0:35", ElapsedText());
        await ClickAsync("Record lecture");
        Assert.Equal("0:00", ElapsedText());
        Assert.Contains("Recording · Live", cut.Markup);
        Assert.True(cut.Find("input[type=range]").HasAttribute("disabled"));

        await cut.InvokeAsync(() => cut.Instance.RecordingTimeChanged(12.5));
        await cut.InvokeAsync(() => cut.Instance.AudioTimeChanged(36, 50, true));
        Assert.Equal("0:12", ElapsedText());
        Assert.Equal(17.25, await cut.InvokeAsync(() => cut.Instance.CaptureTimestampAsync()));
        if (speechSupported)
        {
            await cut.InvokeAsync(() => cut.Instance.SpeechResult("important", true, 5.5));
            Assert.Equal(5.1, line?.StartSec);
        }

        await ClickAsync("Stop recording");
        Assert.Equal("0:00", ElapsedText());
        Assert.False(cut.Find("input[type=range]").HasAttribute("disabled"));
        await cut.InvokeAsync(() => cut.Instance.AudioTimeChanged(6, 20, false));
        Assert.Equal("0:06", ElapsedText());
        Assert.Equal(6, await cut.InvokeAsync(() => cut.Instance.CaptureTimestampAsync()));
    }
}
