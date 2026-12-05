using System.Text.RegularExpressions;

namespace Syllabits.Services;

public interface IConceptTagParser { IReadOnlyList<string> Parse(string markdown); }

public sealed partial class ConceptTagParser : IConceptTagParser
{
    public IReadOnlyList<string> Parse(string markdown)
    {
        var cleaned = FencedCode().Replace(markdown, " ");
        cleaned = InlineCode().Replace(cleaned, " ");
        cleaned = Url().Replace(cleaned, " ");
        return Tag().Matches(cleaned).Select(match => match.Groups[1].Value.ToLowerInvariant()).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
    }

    [GeneratedRegex("```[\\s\\S]*?```|~~~[\\s\\S]*?~~~", RegexOptions.CultureInvariant)] private static partial Regex FencedCode();
    [GeneratedRegex("`[^`\\r\\n]+`", RegexOptions.CultureInvariant)] private static partial Regex InlineCode();
    [GeneratedRegex("(?:https?|ftp)://\\S+", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)] private static partial Regex Url();
    [GeneratedRegex("(?<![\\p{L}\\p{N}_])#([\\p{L}\\p{N}]+(?:-[\\p{L}\\p{N}]+)*)", RegexOptions.CultureInvariant)] private static partial Regex Tag();
}
