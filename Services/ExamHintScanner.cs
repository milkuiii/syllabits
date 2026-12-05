using System.Text.RegularExpressions;
using Syllabits.Models;

namespace Syllabits.Services;

public interface IExamHintScanner
{
    IReadOnlyList<ExamHint> Scan(TranscriptLine line, IEnumerable<string> keywords);
}

public sealed class ExamHintScanner : IExamHintScanner
{
    public static readonly string[] DefaultKeywords = ["exam", "quiz", "test", "important", "will be on", "remember this", "don't forget", "midterm", "final", "homework", "due", "pay attention", "know this"];

    public IReadOnlyList<ExamHint> Scan(TranscriptLine line, IEnumerable<string> keywords) => keywords
        .Where(static keyword => !string.IsNullOrWhiteSpace(keyword))
        .Distinct(StringComparer.OrdinalIgnoreCase)
        .Where(keyword => IsMatch(line.Text, keyword))
        .Select(keyword => new ExamHint(Guid.NewGuid(), line.SessionId, line.StartSec, keyword.Trim(), line.Text))
        .ToArray();

    private static bool IsMatch(string text, string keyword)
    {
        var phrase = Regex.Escape(keyword.Trim()).Replace("\\ ", @"\s+");
        return Regex.IsMatch(text, $@"(?<![\p{{L}}\p{{N}}_]){phrase}(?![\p{{L}}\p{{N}}_])", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(100));
    }
}
