using System.Security.Cryptography;
using AucaExamPortal.Application.Abstractions;
using AucaExamPortal.Application.Auditing;
using AucaExamPortal.Application.Users;
using AucaExamPortal.Domain.Results;
using Microsoft.EntityFrameworkCore;

namespace AucaExamPortal.Application.Results;

public sealed record TranscriptLineDto(
    string CourseCode, string CourseTitle, int Credits, string SessionTitle, DateTimeOffset SatOn, decimal Percentage, string Grade);

public sealed record TranscriptDocumentDto(
    int Id, string StudentName, string? StudentNumber, string VerificationCode, DateTimeOffset IssuedAt, IReadOnlyList<TranscriptLineDto> Lines)
{
    public int TotalCredits => Lines.Sum(l => l.Credits);

    // Weighted by credits, as a four credit course counts for more than a two credit one.
    public decimal WeightedAverage => TotalCredits == 0 ? 0 : decimal.Round(Lines.Sum(l => l.Percentage * l.Credits) / TotalCredits, 1);

    public string OverallGrade => Domain.Results.GradeScale.GradeFor(WeightedAverage);

    // The grade bands written out, for example "A from 80%", so a reader abroad knows what each letter means.
    public static string GradeKey => string.Join(", ", Domain.Results.GradeScale.Bands
        .Select(b => b.MinimumPercentage == 0 ? $"{b.Grade} below {Domain.Results.GradeScale.Bands[^2].MinimumPercentage:0}%" : $"{b.Grade} from {b.MinimumPercentage:0}%"));
}

public sealed record MyTranscriptDto(int Id, string VerificationCode, DateTimeOffset IssuedAt, int CourseCount);

public enum TranscriptVerdict
{
    NotFound,
    Genuine,
    ChangedSinceIssue,
    RecordsTampered,
}

public sealed record VerificationDto(TranscriptVerdict Verdict, TranscriptDocumentDto? Transcript);

public sealed class TranscriptService(
    IAppDbContext db, ICurrentUser currentUser, IUserDirectory userDirectory, ResultService resultService, AuditLog auditLog, TimeProvider clock)
{
    // No 0/O or 1/I/L, so a code read off paper is not mistyped.
    private const string CodeAlphabet = "ABCDEFGHJKMNPQRSTUVWXYZ23456789";

    public static string NormalizeCode(string code) => code.Trim().Replace(" ", string.Empty).ToUpperInvariant();

    public async Task<Result<int>> IssueForCurrentStudentAsync(CancellationToken cancellationToken)
    {
        var studentId = currentUser.UserId
            ?? throw new InvalidOperationException("Only a signed in student can request a transcript.");

        if (!(await resultService.VerifyChainAsync(cancellationToken)).IsIntact)
        {
            return Result<int>.Failure("Transcripts are unavailable while the results record is being checked. Contact the exam office.");
        }

        var publishedSessionIds = await db.ResultPublications.Select(p => p.ExamSessionId).ToListAsync(cancellationToken);
        var entries = await db.ResultEntries
            .Where(r => r.StudentId == studentId && publishedSessionIds.Contains(r.ExamSessionId))
            .ToListAsync(cancellationToken);
        var current = entries.GroupBy(e => e.ExamSessionId).Select(g => g.MaxBy(e => e.Id)!).ToList();
        if (current.Count == 0)
        {
            return Result<int>.Failure("You have no published results yet, so there is nothing to put on a transcript.");
        }

        var transcript = new Transcript(studentId, RandomNumberGenerator.GetString(CodeAlphabet, Transcript.CodeLength), clock.GetUtcNow(), current);
        db.Transcripts.Add(transcript);
        await db.SaveChangesAsync(cancellationToken);
        auditLog.Record("TranscriptIssued", nameof(Transcript), transcript.Id.ToString(), $"{current.Count} results");
        await db.SaveChangesAsync(cancellationToken);
        return Result<int>.Success(transcript.Id);
    }

    public async Task<IReadOnlyList<MyTranscriptDto>> ListForCurrentStudentAsync(CancellationToken cancellationToken)
    {
        var studentId = currentUser.UserId;
        return await db.Transcripts
            .AsNoTracking()
            .Where(t => t.StudentId == studentId)
            .OrderByDescending(t => t.IssuedAt)
            .Select(t => new MyTranscriptDto(t.Id, t.VerificationCode, t.IssuedAt, t.Lines.Count))
            .ToListAsync(cancellationToken);
    }

    // Returns null when the transcript does not exist or belongs to someone else, so students cannot download each other's transcripts.
    public async Task<TranscriptDocumentDto?> GetForCurrentStudentAsync(int transcriptId, CancellationToken cancellationToken)
    {
        var studentId = currentUser.UserId;
        var transcript = await db.Transcripts
            .AsNoTracking()
            .Include(t => t.Lines)
            .SingleOrDefaultAsync(t => t.Id == transcriptId && t.StudentId == studentId, cancellationToken);
        return transcript is null ? null : await ToDocumentAsync(transcript, cancellationToken);
    }

    public async Task<VerificationDto> VerifyAsync(string code, CancellationToken cancellationToken)
    {
        var normalized = NormalizeCode(code);
        var transcript = await db.Transcripts
            .AsNoTracking()
            .Include(t => t.Lines)
            .SingleOrDefaultAsync(t => t.VerificationCode == normalized, cancellationToken);
        if (transcript is null)
        {
            return new VerificationDto(TranscriptVerdict.NotFound, null);
        }

        var document = await ToDocumentAsync(transcript, cancellationToken);
        var chain = await resultService.VerifyChainAsync(cancellationToken);
        if (!chain.IsIntact)
        {
            return new VerificationDto(TranscriptVerdict.RecordsTampered, document);
        }

        var lineIds = transcript.Lines.Select(l => l.ResultEntryId).ToList();
        var shown = await db.ResultEntries.AsNoTracking().Where(r => lineIds.Contains(r.Id)).ToListAsync(cancellationToken);
        var hashesMatch = transcript.Lines.All(l => shown.Any(r => r.Id == l.ResultEntryId && r.Hash == l.ResultHash));

        var sessionIds = shown.Select(r => r.ExamSessionId).ToList();
        var latestIdPerSession = await db.ResultEntries
            .Where(r => r.StudentId == transcript.StudentId && sessionIds.Contains(r.ExamSessionId))
            .GroupBy(r => r.ExamSessionId)
            .Select(g => new { SessionId = g.Key, LatestId = g.Max(r => r.Id) })
            .ToDictionaryAsync(g => g.SessionId, g => g.LatestId, cancellationToken);
        var newerExists = shown.Any(r => latestIdPerSession[r.ExamSessionId] > r.Id);

        var verdict = !hashesMatch ? TranscriptVerdict.RecordsTampered
            : newerExists ? TranscriptVerdict.ChangedSinceIssue
            : TranscriptVerdict.Genuine;
        return new VerificationDto(verdict, document);
    }

    private async Task<TranscriptDocumentDto> ToDocumentAsync(Transcript transcript, CancellationToken cancellationToken)
    {
        var lineIds = transcript.Lines.Select(l => l.ResultEntryId).ToList();
        var lines = await (
            from entry in db.ResultEntries
            join session in db.ExamSessions on entry.ExamSessionId equals session.Id
            where lineIds.Contains(entry.Id)
            select new { entry.Score, entry.MaxScore, session.Course!.Code, session.Course.Title, session.Course.Credits, SessionTitle = session.Title, session.StartsAt })
            .AsNoTracking()
            .ToListAsync(cancellationToken);
        var student = (await userDirectory.GetByIdsAsync([transcript.StudentId], cancellationToken))[transcript.StudentId];

        return new TranscriptDocumentDto(
            transcript.Id,
            student.FullName,
            student.StudentNumber,
            transcript.VerificationCode,
            transcript.IssuedAt,
            lines
                .Select(l =>
                {
                    var percentage = decimal.Round(l.Score / l.MaxScore * 100, 1);
                    return new TranscriptLineDto(l.Code, l.Title, l.Credits, l.SessionTitle, l.StartsAt, percentage, GradeScale.GradeFor(percentage));
                })
                .OrderBy(l => l.SatOn)
                .ToList());
    }
}
