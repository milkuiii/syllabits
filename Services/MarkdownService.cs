using Ganss.Xss;
using Markdig;

namespace Syllabits.Services;

public interface IMarkdownService { string RenderSafe(string markdown); }

public sealed class MarkdownService : IMarkdownService
{
    private readonly MarkdownPipeline pipeline = new MarkdownPipelineBuilder().UseAdvancedExtensions().Build();
    private readonly HtmlSanitizer sanitizer = new();

    public MarkdownService()
    {
        sanitizer.AllowedAttributes.Add("class");
        sanitizer.AllowedSchemes.Remove("data");
    }

    public string RenderSafe(string markdown) => sanitizer.Sanitize(Markdown.ToHtml(markdown ?? string.Empty, pipeline));
}
