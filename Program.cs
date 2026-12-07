using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using Syllabits;
using Syllabits.Services;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

builder.Services.AddScoped(sp => new HttpClient { BaseAddress = new Uri(builder.HostEnvironment.BaseAddress) });
builder.Services.AddScoped<IThemeService, ThemeService>();
builder.Services.AddSingleton<IExamHintScanner, ExamHintScanner>();
builder.Services.AddSingleton<IConceptTagParser, ConceptTagParser>();
builder.Services.AddSingleton<IReviewScheduler, ReviewScheduler>();
builder.Services.AddSingleton<IDashboardStatsService, DashboardStatsService>();
builder.Services.AddScoped<IStorageService, StorageService>();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddScoped<PomodoroTimer>();
builder.Services.AddScoped<SessionState>();
builder.Services.AddScoped<IAudioService, AudioService>();
builder.Services.AddSingleton<IMarkdownService, MarkdownService>();
builder.Services.AddScoped<ISpeechService, SpeechService>();
builder.Services.AddScoped<ITextSelectionService, TextSelectionService>();
builder.Services.AddSingleton<IConceptIndexService, ConceptIndexService>();
builder.Services.AddScoped<IMermaidService, MermaidService>();
builder.Services.AddScoped<IImageService, ImageService>();

await builder.Build().RunAsync();
