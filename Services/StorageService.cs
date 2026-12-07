using Microsoft.JSInterop;
using Microsoft.AspNetCore.Components.Forms;
using Syllabits.Models;

namespace Syllabits.Services;

public interface IStorageService
{
    ValueTask<IReadOnlyList<Course>> GetCoursesAsync();
    ValueTask SaveCourseAsync(Course course);
    ValueTask DeleteCourseAsync(Guid id);
    ValueTask<IReadOnlyList<Session>> GetSessionsAsync();
    ValueTask<Session?> GetSessionAsync(Guid id);
    ValueTask SaveSessionAsync(Session session);
    ValueTask<IReadOnlyList<PracticeCard>> GetCardsAsync();
    ValueTask SaveCardAsync(PracticeCard card);
    ValueTask<UserProfile> GetProfileAsync();
    ValueTask SaveProfileAsync(UserProfile profile);
    ValueTask<PomodoroPreferences> GetPomodoroPreferencesAsync();
    ValueTask SavePomodoroPreferencesAsync(PomodoroPreferences preferences);
    ValueTask<StorageEstimate> EstimateAsync();
    ValueTask ExportAsync();
    ValueTask<ImportSummary> ImportAsync(IBrowserFile file);
}

public sealed record StorageEstimate(long Usage, long Quota);
public sealed record ImportSummary(int Courses, int Sessions, int Blobs);

public sealed class StorageService(IJSRuntime js) : IStorageService, IAsyncDisposable
{
    private IJSObjectReference? module;
    private async ValueTask<IJSObjectReference> ModuleAsync() => module ??= await js.InvokeAsync<IJSObjectReference>("import", "./js/storage.js");

    public async ValueTask<IReadOnlyList<Course>> GetCoursesAsync() => await (await ModuleAsync()).InvokeAsync<Course[]>("all", "courses") ?? [];
    public async ValueTask SaveCourseAsync(Course course) => await (await ModuleAsync()).InvokeVoidAsync("put", "courses", course);
    public async ValueTask DeleteCourseAsync(Guid id) => await (await ModuleAsync()).InvokeVoidAsync("remove", "courses", id);
    public async ValueTask<IReadOnlyList<Session>> GetSessionsAsync() => await (await ModuleAsync()).InvokeAsync<Session[]>("all", "sessions") ?? [];
    public async ValueTask<Session?> GetSessionAsync(Guid id) => await (await ModuleAsync()).InvokeAsync<Session?>("get", "sessions", id);
    public async ValueTask SaveSessionAsync(Session session) => await (await ModuleAsync()).InvokeVoidAsync("put", "sessions", session);
    public async ValueTask<IReadOnlyList<PracticeCard>> GetCardsAsync() => await (await ModuleAsync()).InvokeAsync<PracticeCard[]>("all", "cards") ?? [];
    public async ValueTask SaveCardAsync(PracticeCard card) => await (await ModuleAsync()).InvokeVoidAsync("put", "cards", card);
    public async ValueTask<UserProfile> GetProfileAsync() => await (await ModuleAsync()).InvokeAsync<UserProfile?>("getSetting", "profile") ?? new();
    public async ValueTask SaveProfileAsync(UserProfile profile) => await (await ModuleAsync()).InvokeVoidAsync("putSetting", "profile", profile);
    public async ValueTask<PomodoroPreferences> GetPomodoroPreferencesAsync() =>
        ((await (await ModuleAsync()).InvokeAsync<PomodoroPreferences?>("getSetting", "pomodoro")) ?? new()).Normalize();
    public async ValueTask SavePomodoroPreferencesAsync(PomodoroPreferences preferences) =>
        await (await ModuleAsync()).InvokeVoidAsync("putSetting", "pomodoro", preferences);
    public async ValueTask<StorageEstimate> EstimateAsync() => await (await ModuleAsync()).InvokeAsync<StorageEstimate>("estimate");
    public async ValueTask ExportAsync() => await (await ModuleAsync()).InvokeVoidAsync("exportData");
    public async ValueTask<ImportSummary> ImportAsync(IBrowserFile file) { await using var stream = file.OpenReadStream(1024L * 1024 * 1024); using var reference = new DotNetStreamReference(stream); return await (await ModuleAsync()).InvokeAsync<ImportSummary>("importData", reference); }

    public async ValueTask DisposeAsync() { if (module is not null) await module.DisposeAsync(); }
}
