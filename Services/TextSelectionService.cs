using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
namespace Syllabits.Services;
public interface ITextSelectionService { ValueTask<string> GetSelectedTextAsync(ElementReference element); }
public sealed class TextSelectionService(IJSRuntime js) : ITextSelectionService, IAsyncDisposable
{
    private IJSObjectReference? module;
    public async ValueTask<string> GetSelectedTextAsync(ElementReference element) { module ??= await js.InvokeAsync<IJSObjectReference>("import", "./js/selection.js"); return await module.InvokeAsync<string>("selectedText", element); }
    public async ValueTask DisposeAsync() { if (module is not null) await module.DisposeAsync(); }
}
