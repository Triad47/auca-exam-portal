using AucaExamPortal.Application.QuestionBank;
using AucaExamPortal.Domain.Attempts;
using AucaExamPortal.Domain.QuestionBank;

namespace AucaExamPortal.Application.Exams;

public sealed record ExamRowDto(int Id, int ExamSessionId, string Title, DateTimeOffset? PublishedAt, string? SessionName = null);
public sealed record SelectionRuleRequest(string Topic, QuestionDifficulty Difficulty, int Count, decimal QuestionMarks, QuestionType? Type);
public sealed record SelectionRuleDto(int Id, SelectionRuleRequest Rule);
public sealed record ExamSectionDto(int Id, string Title, IReadOnlyList<SelectionRuleDto> Rules, IReadOnlyList<int> QuestionIds);
public sealed record ExamDetailsDto(int Id, int ExamSessionId, int CourseId, string Title, DateTimeOffset? PublishedAt, IReadOnlyList<ExamSectionDto> Sections, string? SessionName = null);
public sealed record PublishedQuestionPool(int Count, IReadOnlyList<ApprovedQuestionDto> Questions);
public sealed record PublishedSection(string Title, IReadOnlyList<ApprovedQuestionDto> FixedQuestions, IReadOnlyList<PublishedQuestionPool> Pools);
public sealed record PublishedExamContent(IReadOnlyList<PublishedSection> Sections);

// What a student sees before the clock starts: length, number of questions, marks, and whether they already began.
// Pools draw questions at random, so total marks can vary between papers when pooled questions carry different marks.
public sealed record ExamBriefingDto(
    int SessionId, string CourseCode, string Title, string RoomName, DateTimeOffset StartsAt, DateTimeOffset EndsAt,
    int ExtraTimePercent, bool IsPublished, int QuestionCount, decimal MinMarks, decimal MaxMarks, AttemptStatus? AttemptStatus);

public sealed record ExamPaperDto(Guid Id, int ExamSessionId, IReadOnlyList<PaperSectionDto> Sections);
public sealed record PaperSectionDto(string Title, IReadOnlyList<PaperQuestionDto> Questions);
public sealed record PaperQuestionDto(Guid Id, string Text, QuestionType Type, decimal Marks, IReadOnlyList<PaperOptionDto> Options);
public sealed record PaperOptionDto(Guid Id, string Text);

// These snapshots are for server-side grading. Only the explicit student DTOs leave the paper service for the exam room.
public sealed record PaperSnapshot(IReadOnlyList<PaperSectionSnapshot> Sections);
public sealed record PaperSectionSnapshot(string Title, IReadOnlyList<PaperQuestionSnapshot> Questions);
public sealed record PaperQuestionSnapshot(Guid Id, int SourceQuestionId, SaveQuestionRequest Content, IReadOnlyList<PaperOptionSnapshot> Options);
public sealed record PaperOptionSnapshot(Guid Id, string Text, bool IsCorrect);
internal sealed record PaperForGradingDto(Guid Id, int ExamSessionId, int CourseId, string StudentId, PaperSnapshot Content);
