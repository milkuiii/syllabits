using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.JSInterop;
namespace Syllabits.Services;
public interface IMermaidService { ValueTask<string?> RenderAsync(ElementReference element, string source, Guid id); ValueTask<bool> ExportSvgAsync(ElementReference element, string filename); }
public interface IImageService { ValueTask<string> LoadAsync(ElementReference element, IBrowserFile file, string blobId); ValueTask<bool> RestoreAsync(ElementReference element, string blobId); }
public sealed class MermaidService(IJSRuntime js) : IMermaidService, IAsyncDisposable
{
    private IJSObjectReference? module; private async ValueTask<IJSObjectReference> ModuleAsync() => module ??= await js.InvokeAsync<IJSObjectReference>("import", "./js/mermaid.js");
    public async ValueTask<string?> RenderAsync(ElementReference element, string source, Guid id) => await (await ModuleAsync()).InvokeAsync<string?>("render", element, source, id);
    public async ValueTask<bool> ExportSvgAsync(ElementReference element, string filename) => await (await ModuleAsync()).InvokeAsync<bool>("exportSvg", element, filename);
    public async ValueTask DisposeAsync() { if (module is not null) await module.DisposeAsync(); }
}
public sealed class ImageService(IJSRuntime js) : IImageService, IAsyncDisposable
{
    private IJSObjectReference? module; private async ValueTask<IJSObjectReference> ModuleAsync() => module ??= await js.InvokeAsync<IJSObjectReference>("import", "./js/image.js");
    public async ValueTask<string> LoadAsync(ElementReference element, IBrowserFile file, string blobId) { await using var stream = file.OpenReadStream(40 * 1024 * 1024); using var reference = new DotNetStreamReference(stream); return await (await ModuleAsync()).InvokeAsync<string>("loadStream", element, reference, file.ContentType, blobId, 2000); }
    public async ValueTask<bool> RestoreAsync(ElementReference element, string blobId) => await (await ModuleAsync()).InvokeAsync<bool>("loadStored", element, blobId);
    public async ValueTask DisposeAsync() { if (module is not null) { await module.InvokeVoidAsync("dispose"); await module.DisposeAsync(); } }
}
