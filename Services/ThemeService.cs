using Microsoft.JSInterop;
using Syllabits.Models;

namespace Syllabits.Services;

public interface IThemeService
{
    ThemePreference Current { get; }
    ValueTask InitializeAsync();
    ValueTask<ThemePreference> ToggleAsync();
}

public sealed class ThemeService(IJSRuntime js) : IThemeService, IAsyncDisposable
{
    private IJSObjectReference? module;
    public ThemePreference Current { get; private set; } = ThemePreference.System;

    public async ValueTask InitializeAsync()
    {
        module ??= await js.InvokeAsync<IJSObjectReference>("import", "./js/theme.js");
        var value = await module.InvokeAsync<string>("initialize");
        Current = Enum.TryParse<ThemePreference>(value, true, out var parsed) ? parsed : ThemePreference.System;
    }

    public async ValueTask<ThemePreference> ToggleAsync()
    {
        await InitializeAsync();
        var value = await module!.InvokeAsync<string>("toggle");
        Current = Enum.Parse<ThemePreference>(value, true);
        return Current;
    }

    public async ValueTask DisposeAsync()
    {
        if (module is not null) await module.DisposeAsync();
    }
}
