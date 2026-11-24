using AucaExamPortal.Domain.Academic;
using AucaExamPortal.Domain.Attempts;
using AucaExamPortal.Domain.Auditing;
using AucaExamPortal.Domain.Integrity;
using AucaExamPortal.Domain.Notifications;
using AucaExamPortal.Domain.Results;
using AucaExamPortal.Domain.Scheduling;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;

namespace AucaExamPortal.Application.Abstractions;

public interface IAppDbContext
{
    DbSet<Faculty> Faculties { get; }

    DbSet<Department> Departments { get; }

    DbSet<Course> Courses { get; }

    DbSet<AuditEntry> AuditEntries { get; }

    DbSet<Room> Rooms { get; }

    DbSet<ExamSession> ExamSessions { get; }

    DbSet<Accommodation> Accommodations { get; }

    DbSet<ResultEntry> ResultEntries { get; }

    DbSet<ResultPublication> ResultPublications { get; }

    DbSet<Appeal> Appeals { get; }

    DbSet<Transcript> Transcripts { get; }

    DbSet<EmailMessage> EmailMessages { get; }

    DbSet<Attempt> Attempts { get; }

    DbSet<AttemptAnswer> AttemptAnswers { get; }

    DbSet<ExamIntegrityPolicy> ExamIntegrityPolicies { get; }

    DbSet<IntegrityEvent> IntegrityEvents { get; }

    DatabaseFacade Database { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
