using Syllabits.Models;
namespace Syllabits.Services;
public sealed record ConceptLink(string Tag, Course Course, Session Session, NoteBlock Block, string Snippet);
public interface IConceptIndexService { IReadOnlyDictionary<string, IReadOnlyList<ConceptLink>> Build(IEnumerable<Course> courses, IEnumerable<Session> sessions); }
public sealed class ConceptIndexService : IConceptIndexService
{
    public IReadOnlyDictionary<string, IReadOnlyList<ConceptLink>> Build(IEnumerable<Course> courses, IEnumerable<Session> sessions)
    {
        var courseMap = courses.ToDictionary(x => x.Id);
        return sessions.Where(x => courseMap.ContainsKey(x.CourseId)).SelectMany(session => session.Blocks.SelectMany(block => block.Tags.Select(tag => new ConceptLink(tag.ToLowerInvariant(), courseMap[session.CourseId], session, block, Snippet(block.Markdown)))))
            .GroupBy(x => x.Tag, StringComparer.OrdinalIgnoreCase).OrderByDescending(x => x.Count()).ThenBy(x => x.Key).ToDictionary(x => x.Key, x => (IReadOnlyList<ConceptLink>)x.ToArray(), StringComparer.OrdinalIgnoreCase);
    }
    private static string Snippet(string markdown) { var value = markdown.Replace("\r", " ").Replace("\n", " ").Trim(); return value.Length <= 120 ? value : string.Concat(value.AsSpan(0, 117), "…"); }
}
