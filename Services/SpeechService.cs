using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using System.Diagnostics.CodeAnalysis;
namespace Syllabits.Services;
public sealed record SpeechPhrase(double StartSec, string Text);

public interface ISpeechService
{
    ValueTask<bool> IsSupportedAsync();
    ValueTask<bool> StartAsync(ElementReference player, object callback);
    ValueTask StopAsync();
    ValueTask<SpeechPhrase[]?> TranscribeFileAsync(ElementReference player, string blobId);
    ValueTask CancelFileAsync(ElementReference player);
}
public sealed class SpeechService(IJSRuntime js) : ISpeechService, IAsyncDisposable
{
    private IJSObjectReference? module; private async ValueTask<IJSObjectReference> ModuleAsync() => module ??= await js.InvokeAsync<IJSObjectReference>("import", "./js/speech.js");
    public async ValueTask<bool> IsSupportedAsync() => await (await ModuleAsync()).InvokeAsync<bool>("supported");
    public async ValueTask<bool> StartAsync(ElementReference player, object callback) =>
        await (await ModuleAsync()).InvokeAsync<bool>("start", player, callback);
    [DynamicDependency(DynamicallyAccessedMemberTypes.PublicConstructors | DynamicallyAccessedMemberTypes.PublicProperties, typeof(SpeechPhrase))]
    public async ValueTask<SpeechPhrase[]?> TranscribeFileAsync(ElementReference player, string blobId) =>
        await (await ModuleAsync()).InvokeAsync<SpeechPhrase[]?>("transcribeFile", CancellationToken.None, player, blobId);
    public async ValueTask CancelFileAsync(ElementReference player)
    {
        if (module is not null) await module.InvokeVoidAsync("cancelFile", player);
    }
    public async ValueTask StopAsync() { if (module is not null) await module.InvokeVoidAsync("stop"); }
    public async ValueTask DisposeAsync() { if (module is not null) { await module.InvokeVoidAsync("stop"); await module.DisposeAsync(); } }
}
