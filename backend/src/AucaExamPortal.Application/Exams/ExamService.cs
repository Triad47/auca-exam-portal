using System.Text.Json;
using AucaExamPortal.Application.Abstractions;
using AucaExamPortal.Application.Academic;
using AucaExamPortal.Application.Auditing;
using AucaExamPortal.Application.QuestionBank;
using AucaExamPortal.Application.Scheduling;
using AucaExamPortal.Domain.Exams;
using AucaExamPortal.Domain.QuestionBank;
using Microsoft.EntityFrameworkCore;

namespace AucaExamPortal.Application.Exams;

public sealed class ExamService(
    IAppDbContext db, CourseService courses, ScheduleService scheduling,
    QuestionBankService questions, AuditLog auditLog, TimeProvider clock)
{
    private const string AccessError = "This exam is unavailable. Choose an exam for a course assigned to you.";

    // Only sessions that have not started can take a new exam, so older ones would just fail on save.
    public async Task<IReadOnlyList<SessionListItemDto>> ListSessionsAsync(CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow();
        return (await scheduling.ListForCurrentLecturerAsync(cancellationToken)).Where(s => s.StartsAt > now).ToList();
    }

    public async Task<PagedList<ExamRowDto>> ListAsync(int page, CancellationToken cancellationToken)
    {
        var taught = (await courses.ListTaughtByCurrentUserAsync(cancellationToken)).Select(c => c.Id).ToList();
        var exams = await db.Exams.AsNoTracking().Where(e => taught.Contains(e.CourseId)).OrderByDescending(e => e.Id)
            .Select(e => new ExamRowDto(e.Id, e.ExamSessionId, e.Title, e.PublishedAt, null)).ToPagedListAsync(page, cancellationToken);
        var names = await scheduling.GetSessionNamesAsync(exams.Items.Select(e => e.ExamSessionId).Distinct().ToList(), cancellationToken);
        return new PagedList<ExamRowDto>(exams.Items.Select(e => e with { SessionName = names.GetValueOrDefault(e.ExamSessionId) }).ToList(),
            exams.Page, exams.PageSize, exams.TotalCount);
    }

    public async Task<Result<int>> CreateAsync(int examSessionId, string title, CancellationToken cancellationToken)
    {
        var session = await scheduling.GetSessionAsync(examSessionId, cancellationToken);
        if (session is null || !await courses.CanTeachAsync(session.CourseId, cancellationToken))
        {
            return Result<int>.Failure(AccessError);
        }

        if (string.IsNullOrWhiteSpace(title) || title.Length > 150 || session.StartsAt <= clock.GetUtcNow())
        {
            return Result<int>.Failure("Enter an exam title of 150 characters or fewer and choose a session that has not started.");
        }

        if (await db.Exams.AnyAsync(e => e.ExamSessionId == examSessionId, cancellationToken))
        {
            return Result<int>.Failure("This session already has an exam. Open its existing exam.");
        }

        var exam = new Exam(examSessionId, session.CourseId, title);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        db.Exams.Add(exam);
        await db.SaveChangesAsync(cancellationToken);
        auditLog.Record("ExamCreated", nameof(Exam), exam.Id.ToString(), $"Session {examSessionId}");
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return Result<int>.Success(exam.Id);
    }

    public async Task<ExamDetailsDto?> GetAsync(int examId, CancellationToken cancellationToken)
    {
        var exam = await db.Exams.AsNoTracking().Where(e => e.Id == examId)
            .Select(e => new ExamDetailsDto(e.Id, e.ExamSessionId, e.CourseId, e.Title, e.PublishedAt,
                e.Sections.OrderBy(s => s.DisplayOrder).Select(s => new ExamSectionDto(s.Id, s.Title,
                    s.Rules.OrderBy(r => r.Id).Select(r => new SelectionRuleDto(r.Id,
                        new SelectionRuleRequest(r.Topic, r.Difficulty, r.Count, r.QuestionMarks, r.Type))).ToList(),
                    s.Questions.OrderBy(q => q.Id).Select(q => q.QuestionId).ToList())).ToList(), null))
            .SingleOrDefaultAsync(cancellationToken);
        if (exam is null || !await courses.CanTeachAsync(exam.CourseId, cancellationToken)) { return null; }
        var names = await scheduling.GetSessionNamesAsync([exam.ExamSessionId], cancellationToken);
        return exam with { SessionName = names.GetValueOrDefault(exam.ExamSessionId) };
    }

    public async Task<Result<IReadOnlyList<ApprovedQuestionDto>>> ListQuestionsAsync(int examId, CancellationToken cancellationToken)
    {
        var exam = await GetAsync(examId, cancellationToken);
        return exam is null ? Result<IReadOnlyList<ApprovedQuestionDto>>.Failure(AccessError)
            : await questions.ListApprovedAsync(exam.CourseId, cancellationToken);
    }

    public async Task<Result> AddSectionAsync(int examId, string title, CancellationToken cancellationToken)
    {
        var exam = await FindEditableAsync(examId, cancellationToken);
        if (exam is null) { return Result.Failure(AccessError); }
        if (string.IsNullOrWhiteSpace(title) || title.Length > 150 || exam.Sections.Count >= 20)
        {
            return Result.Failure("Enter a section title of 150 characters or fewer. An exam may have at most 20 sections.");
        }

        exam.AddSection(title);
        return await SaveAsync(exam, "ExamSectionAdded", cancellationToken);
    }

    public async Task<Result> AddRuleAsync(int examId, int sectionId, SelectionRuleRequest request, CancellationToken cancellationToken)
    {
        var exam = await FindEditableAsync(examId, cancellationToken);
        var section = exam?.Sections.SingleOrDefault(s => s.Id == sectionId);
        if (exam is null || section is null) { return Result.Failure(AccessError); }
        if (string.IsNullOrWhiteSpace(request.Topic) || request.Topic.Length > Question.MaxTopicLength ||
            !Enum.IsDefined(request.Difficulty) || (request.Type.HasValue && !Enum.IsDefined(request.Type.Value)) ||
            request.Count is < 1 or > 100 || request.QuestionMarks <= 0 || request.QuestionMarks > Question.MaxMarks ||
            decimal.Round(request.QuestionMarks, 2) != request.QuestionMarks || section.Rules.Count >= 20)
        {
            return Result.Failure("Choose a topic, difficulty and 1 to 100 questions. Enter marks above zero and at most 1000 with up to two decimal places. Use at most 20 rules per section.");
        }

        section.Rules.Add(new ExamSelectionRule(sectionId, request.Topic, request.Difficulty, request.Count, request.QuestionMarks, request.Type));
        return await SaveAsync(exam, "ExamSelectionRuleAdded", cancellationToken);
    }

    public async Task<Result> AddQuestionAsync(int examId, int sectionId, int questionId, CancellationToken cancellationToken)
    {
        var exam = await FindEditableAsync(examId, cancellationToken);
        var section = exam?.Sections.SingleOrDefault(s => s.Id == sectionId);
        if (exam is null || section is null) { return Result.Failure(AccessError); }
        var approved = await questions.ListApprovedAsync(exam.CourseId, cancellationToken);
        if (!approved.Succeeded || !approved.Value.Any(q => q.Id == questionId) ||
            exam.Sections.Any(s => s.Questions.Any(q => q.QuestionId == questionId)))
        {
            return Result.Failure("Choose an approved question from this course that is not already in the exam.");
        }

        section.Questions.Add(new ExamSectionQuestion(sectionId, questionId));
        return await SaveAsync(exam, "ExamQuestionAdded", cancellationToken);
    }

    public async Task<Result> RemoveAsync(int examId, int sectionId, string entryType, int entryId, CancellationToken cancellationToken)
    {
        var exam = await FindEditableAsync(examId, cancellationToken);
        var section = exam?.Sections.SingleOrDefault(s => s.Id == sectionId);
        if (exam is null || section is null) { return Result.Failure(AccessError); }
        switch (entryType)
        {
            case "section": exam.Sections.Remove(section); break;
            case "rule":
                var rule = section.Rules.SingleOrDefault(r => r.Id == entryId);
                if (rule is null) { return Result.Failure("This rule no longer exists. Reload the exam."); }
                section.Rules.Remove(rule);
                break;
            case "question":
                var question = section.Questions.SingleOrDefault(q => q.QuestionId == entryId);
                if (question is null) { return Result.Failure("This question is no longer selected. Reload the exam."); }
                section.Questions.Remove(question);
                break;
            default: return Result.Failure("Choose a section, rule or question to remove.");
        }

        return await SaveAsync(exam, "ExamEntryRemoved", cancellationToken);
    }

    public async Task<Result> PublishAsync(int examId, CancellationToken cancellationToken)
    {
        var exam = await FindEditableAsync(examId, cancellationToken);
        if (exam is null) { return Result.Failure(AccessError); }
        var approved = await questions.ListApprovedAsync(exam.CourseId, cancellationToken);
        if (!approved.Succeeded) { return Result.Failure(approved.Error!); }
        var content = BuildPublishedContent(exam, approved.Value);
        if (!content.Succeeded) { return Result.Failure(content.Error!); }
        exam.Publish(JsonSerializer.Serialize(content.Value), clock.GetUtcNow());
        return await SaveAsync(exam, "ExamPublished", cancellationToken);
    }

    public async Task<Result> UnpublishAsync(int examId, CancellationToken cancellationToken)
    {
        var exam = await db.Exams.SingleOrDefaultAsync(e => e.Id == examId, cancellationToken);
        if (exam is null || !exam.PublishedAt.HasValue || !await courses.CanTeachAsync(exam.CourseId, cancellationToken))
        {
            return Result.Failure(AccessError);
        }

        var session = await scheduling.GetSessionAsync(exam.ExamSessionId, cancellationToken);
        if (session is null || session.StartsAt <= clock.GetUtcNow() || await db.ExamPapers.AnyAsync(p => p.ExamId == examId, cancellationToken))
        {
            return Result.Failure("This exam can no longer change because its session has started. Contact the exam office.");
        }

        exam.Unpublish();
        return await SaveAsync(exam, "ExamUnpublished", cancellationToken);
    }

    private async Task<Exam?> FindEditableAsync(int examId, CancellationToken cancellationToken)
    {
        var exam = await db.Exams.Include(e => e.Sections).ThenInclude(s => s.Rules)
            .Include(e => e.Sections).ThenInclude(s => s.Questions).SingleOrDefaultAsync(e => e.Id == examId, cancellationToken);
        if (exam is null || exam.PublishedAt.HasValue || !await courses.CanTeachAsync(exam.CourseId, cancellationToken)) { return null; }
        var session = await scheduling.GetSessionAsync(exam.ExamSessionId, cancellationToken);
        return session is not null && session.StartsAt > clock.GetUtcNow() ? exam : null;
    }

    private async Task<Result> SaveAsync(Exam exam, string action, CancellationToken cancellationToken)
    {
        exam.Touch();
        auditLog.Record(action, nameof(Exam), exam.Id.ToString(), $"Session {exam.ExamSessionId}");
        try { await db.SaveChangesAsync(cancellationToken); }
        catch (DbUpdateConcurrencyException) { return Result.Failure("Another lecturer changed this exam. Reload it before saving again."); }
        return Result.Success();
    }

    private static Result<PublishedExamContent> BuildPublishedContent(Exam exam, IReadOnlyList<ApprovedQuestionDto> approved)
    {
        if (exam.Sections.Count == 0) { return Result<PublishedExamContent>.Failure("Add at least one section before publishing."); }
        var fixedIds = exam.Sections.SelectMany(s => s.Questions.Select(q => q.QuestionId)).ToHashSet();
        var reserved = new HashSet<int>(fixedIds);
        var sections = new List<PublishedSection>();
        foreach (var section in exam.Sections.OrderBy(s => s.DisplayOrder))
        {
            var selected = approved.Where(q => section.Questions.Any(sq => sq.QuestionId == q.Id)).ToList();
            if (selected.Count != section.Questions.Count) { return Result<PublishedExamContent>.Failure("A selected question is no longer approved. Remove it or request approval again."); }
            var pools = new List<PublishedQuestionPool>();
            foreach (var rule in section.Rules.OrderBy(r => r.Id))
            {
                var candidates = approved.Where(q => !fixedIds.Contains(q.Id) && q.Content.Topic.Equals(rule.Topic, StringComparison.OrdinalIgnoreCase) &&
                    q.Content.Difficulty == rule.Difficulty && q.Content.Marks == rule.QuestionMarks && (!rule.Type.HasValue || q.Content.Type == rule.Type)).ToList();
                if (candidates.Count < rule.Count) { return Result<PublishedExamContent>.Failure($"Section {section.Title} needs {rule.Count} approved questions for topic {rule.Topic} at {rule.QuestionMarks} marks each. Add questions or change the rule."); }
                if (candidates.Any(q => reserved.Contains(q.Id))) { return Result<PublishedExamContent>.Failure("Selection rules overlap. Use distinct topics, difficulties, types or marks so a question cannot be selected twice."); }
                reserved.UnionWith(candidates.Select(q => q.Id));
                pools.Add(new PublishedQuestionPool(rule.Count, candidates));
            }

            if (selected.Count == 0 && pools.Count == 0) { return Result<PublishedExamContent>.Failure($"Section {section.Title} is empty. Add questions or a selection rule."); }
            sections.Add(new PublishedSection(section.Title, selected, pools));
        }

        var maxScore = sections.Sum(s => s.FixedQuestions.Sum(q => q.Content.Marks) + s.Pools.Sum(p => p.Count * p.Questions[0].Content.Marks));
        if (maxScore > 99999.99m)
        {
            return Result<PublishedExamContent>.Failure("The exam exceeds the Results limit of 99999.99 marks. Reduce the question count or marks before publishing.");
        }

        return Result<PublishedExamContent>.Success(new PublishedExamContent(sections));
    }
}
