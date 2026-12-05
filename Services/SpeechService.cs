using Microsoft.JSInterop;
namespace Syllabits.Services;
public interface ISpeechService { ValueTask<bool> IsSupportedAsync(); ValueTask<bool> StartAsync(object callback); ValueTask StopAsync(); }
public sealed class SpeechService(IJSRuntime js) : ISpeechService, IAsyncDisposable
{
    private IJSObjectReference? module; private async ValueTask<IJSObjectReference> ModuleAsync() => module ??= await js.InvokeAsync<IJSObjectReference>("import", "./js/speech.js");
    public async ValueTask<bool> IsSupportedAsync() => await (await ModuleAsync()).InvokeAsync<bool>("supported");
    public async ValueTask<bool> StartAsync(object callback) => await (await ModuleAsync()).InvokeAsync<bool>("start", callback);
    public async ValueTask StopAsync() { if (module is not null) await module.InvokeVoidAsync("stop"); }
    public async ValueTask DisposeAsync() { if (module is not null) { await module.InvokeVoidAsync("stop"); await module.DisposeAsync(); } }
}
