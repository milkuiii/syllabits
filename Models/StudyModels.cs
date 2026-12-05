namespace Syllabits.Models;

public sealed record Course(Guid Id, string Name, string Color, DateTimeOffset UpdatedAt);

public sealed class Session
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid CourseId { get; set; }
    public string Title { get; set; } = "Untitled session";
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public string? AudioBlobId { get; set; }
    public double AudioDurationSec { get; set; }
    public List<NoteBlock> Blocks { get; set; } = [];
    public List<TranscriptLine> Transcript { get; set; } = [];
    public List<ExamHint> ExamHints { get; set; } = [];
    public List<LoopMarker> LoopMarkers { get; set; } = [];
}

public sealed class NoteBlock
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid SessionId { get; set; }
    public NoteBlockType Type { get; set; }
    public double TimestampSec { get; set; }
    public string Markdown { get; set; } = string.Empty;
    public string? ImageBlobId { get; set; }
    public string? MermaidSource { get; set; }
    public List<string> Tags { get; set; } = [];
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;
}

public sealed record TranscriptLine(Guid Id, Guid SessionId, double StartSec, string Text);
public sealed record ExamHint(Guid Id, Guid SessionId, double TimestampSec, string MatchedPhrase, string Text, bool Dismissed = false);

public sealed class PracticeCard
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid SessionId { get; set; }
    public Guid SourceBlockId { get; set; }
    public string Question { get; set; } = string.Empty;
    public string Answer { get; set; } = string.Empty;
    public Mastery Mastery { get; set; } = Mastery.New;
    public DateTimeOffset NextReviewAt { get; set; } = DateTimeOffset.UtcNow;
    public int IntervalDays { get; set; }
    public double EaseFactor { get; set; } = 2.5;
}

public sealed record LoopMarker(Guid Id, Guid SessionId, double StartSec, double EndSec, string Label);

public enum NoteBlockType { Markdown, Whiteboard }
public enum Mastery { New, NeedsReview, Learning, Mastered }
public enum ReviewRating { Again, Hard, Good, Easy }
public sealed record PracticeCardRequest(Guid SourceBlockId, string Question, string Answer);
