using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.JSInterop;

namespace Syllabits.Services;

public sealed record AudioAsset(string BlobId, double Duration, string MimeType);

public interface IAudioService
{
    ValueTask InitializeAsync(ElementReference element, object callback);
    ValueTask<AudioAsset?> LoadFileAsync(ElementReference element, IBrowserFile file, string blobId);
    ValueTask<AudioAsset?> LoadStoredAsync(ElementReference element, string blobId);
    ValueTask StartRecordingAsync(ElementReference element, object callback);
    ValueTask<double> GetRecordingElapsedSecondsAsync(ElementReference element);
    ValueTask<AudioAsset?> StopRecordingAsync(ElementReference element, string blobId);
    ValueTask ClearAsync(ElementReference element);
    ValueTask ToggleAsync(ElementReference element);
    ValueTask SeekAsync(ElementReference element, double seconds, bool play = false);
    ValueTask SkipAsync(ElementReference element, double delta);
    ValueTask SetSpeedAsync(ElementReference element, double speed);
    ValueTask DisposePlayerAsync(ElementReference element);
}

public sealed class AudioService(IJSRuntime js) : IAudioService, IAsyncDisposable
{
    private const long MaxAudioBytes = 1024L * 1024 * 1024;
    private IJSObjectReference? module;
    private async ValueTask<IJSObjectReference> ModuleAsync() => module ??= await js.InvokeAsync<IJSObjectReference>("import", "./js/audio.js");
    public async ValueTask InitializeAsync(ElementReference element, object callback) => await (await ModuleAsync()).InvokeVoidAsync("initialize", element, callback);
    public async ValueTask<AudioAsset?> LoadFileAsync(ElementReference element, IBrowserFile file, string blobId)
    {
        await using var stream = file.OpenReadStream(MaxAudioBytes);
        using var reference = new DotNetStreamReference(stream);
        return await (await ModuleAsync()).InvokeAsync<AudioAsset?>("loadStream", element, reference, file.ContentType, blobId);
    }
    public async ValueTask<AudioAsset?> LoadStoredAsync(ElementReference element, string blobId) => await (await ModuleAsync()).InvokeAsync<AudioAsset?>("loadStored", element, blobId);
    public async ValueTask StartRecordingAsync(ElementReference element, object callback) =>
        await (await ModuleAsync()).InvokeVoidAsync("startRecording", element, callback);
    public async ValueTask<double> GetRecordingElapsedSecondsAsync(ElementReference element) =>
        await (await ModuleAsync()).InvokeAsync<double>("getRecordingElapsedSeconds", element);
    public async ValueTask<AudioAsset?> StopRecordingAsync(ElementReference element, string blobId) => await (await ModuleAsync()).InvokeAsync<AudioAsset?>("stopRecording", element, blobId);
    public async ValueTask ClearAsync(ElementReference element) => await (await ModuleAsync()).InvokeVoidAsync("clear", element);
    public async ValueTask ToggleAsync(ElementReference element) => await (await ModuleAsync()).InvokeVoidAsync("toggle", element);
    public async ValueTask SeekAsync(ElementReference element, double seconds, bool play = false) => await (await ModuleAsync()).InvokeVoidAsync("seek", element, seconds, play);
    public async ValueTask SkipAsync(ElementReference element, double delta) => await (await ModuleAsync()).InvokeVoidAsync("skip", element, delta);
    public async ValueTask SetSpeedAsync(ElementReference element, double speed) => await (await ModuleAsync()).InvokeVoidAsync("speed", element, speed);
    public async ValueTask DisposePlayerAsync(ElementReference element) { if (module is not null) await module.InvokeVoidAsync("dispose", element); }
    public async ValueTask DisposeAsync() { if (module is not null) await module.DisposeAsync(); }
}
