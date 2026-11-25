using AucaExamPortal.Application.Abstractions;
using AucaExamPortal.Application.Auditing;
using AucaExamPortal.Domain.QuestionBank;
using AucaExamPortal.Domain.Users;
using Microsoft.EntityFrameworkCore;

namespace AucaExamPortal.Application.QuestionBank;

public sealed class QuestionModerationService(IAppDbContext db, ICurrentUser currentUser, AuditLog auditLog)
{
    public async Task<PagedList<QuestionRowDto>> ListAsync(int page, CancellationToken cancellationToken) =>
        await db.Questions.AsNoTracking()
            .Where(q => currentUser.IsInRole(Roles.Moderator) && q.Status == QuestionStatus.Submitted && q.CreatedById != currentUser.UserId)
            .OrderBy(q => q.Id)
            .Select(q => new QuestionRowDto(q.Id, q.CourseId, q.Text, q.Topic, q.Type, q.Difficulty, q.Marks, q.Status))
            .ToPagedListAsync(page, cancellationToken);

    public Task<QuestionDetailsDto?> GetAsync(int questionId, CancellationToken cancellationToken) =>
        QuestionBankService.Project(db.Questions.Where(q => currentUser.IsInRole(Roles.Moderator) &&
            q.Id == questionId && q.Status == QuestionStatus.Submitted && q.CreatedById != currentUser.UserId))
            .SingleOrDefaultAsync(cancellationToken);

    public async Task<Result> DecideAsync(int questionId, bool approve, string? comment, CancellationToken cancellationToken)
    {
        var question = await db.Questions.SingleOrDefaultAsync(q => q.Id == questionId, cancellationToken);
        if (!currentUser.IsInRole(Roles.Moderator) || question is null || question.CreatedById == currentUser.UserId)
        {
            return Result.Failure("This question is unavailable for review. Ask another moderator to review your own questions.");
        }

        if (question.Status != QuestionStatus.Submitted)
        {
            return Result.Failure("This question has already been reviewed. Reload the review queue.");
        }

        if ((!approve && string.IsNullOrWhiteSpace(comment)) || comment?.Length > 2000)
        {
            return Result.Failure("When returning a question, explain what to change in 2000 characters or fewer.");
        }

        if (approve) { question.Approve(); }
        else { question.Return(comment!); }
        auditLog.Record(approve ? "QuestionApproved" : "QuestionReturned", nameof(Question), question.Id.ToString(),
            approve ? "Approved for exam use" : "Returned for revision");
        try { await db.SaveChangesAsync(cancellationToken); }
        catch (DbUpdateConcurrencyException) { return Result.Failure("Another moderator reviewed this question. Reload the review queue."); }
        return Result.Success();
    }
}
