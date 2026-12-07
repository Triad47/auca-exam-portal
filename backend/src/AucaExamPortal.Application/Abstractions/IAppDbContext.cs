using AucaExamPortal.Domain.Academic;
using AucaExamPortal.Domain.Attempts;
using AucaExamPortal.Domain.Auditing;
using AucaExamPortal.Domain.Integrity;
using AucaExamPortal.Domain.Notifications;
using AucaExamPortal.Domain.QuestionBank;
using AucaExamPortal.Domain.Exams;
using AucaExamPortal.Domain.Grading;
using AucaExamPortal.Domain.Results;
using AucaExamPortal.Domain.Scheduling;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;

namespace AucaExamPortal.Application.Abstractions;

public interface IAppDbContext
{
    DbSet<Question> Questions { get; }
    DbSet<Exam> Exams { get; }
    DbSet<ExamPaper> ExamPapers { get; }
    DbSet<GradingSubmission> GradingSubmissions { get; }
    DbSet<Faculty> Faculties { get; }

    DbSet<Department> Departments { get; }

    DbSet<Course> Courses { get; }

    DbSet<AuditEntry> AuditEntries { get; }

    DbSet<Room> Rooms { get; }

    DbSet<ExamSession> ExamSessions { get; }

    DbSet<Accommodation> Accommodations { get; }

    DbSet<ResultEntry> ResultEntries { get; }
    DbSet<ResultChainCheckpoint> ResultChainCheckpoints { get; }

    DbSet<ResultPublication> ResultPublications { get; }

    DbSet<Appeal> Appeals { get; }

    DbSet<Transcript> Transcripts { get; }

    DbSet<EmailMessage> EmailMessages { get; }

    DbSet<Attempt> Attempts { get; }

    DbSet<AttemptAnswer> AttemptAnswers { get; }

    DbSet<ExamIntegrityPolicy> ExamIntegrityPolicies { get; }

    DbSet<IntegrityEvent> IntegrityEvents { get; }

    DbSet<AttendanceRecord> AttendanceRecords { get; }

    DbSet<IncidentReport> IncidentReports { get; }

    DbSet<IntegrityDefaults> IntegrityDefaults { get; }

    DbSet<Domain.Settings.PortalSettings> PortalSettings { get; }

    DbSet<IntegrityCase> IntegrityCases { get; }

    DatabaseFacade Database { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
