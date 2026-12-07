using AucaExamPortal.Application.Abstractions;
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
using AucaExamPortal.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace AucaExamPortal.Infrastructure.Persistence;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options)
    : IdentityDbContext<ApplicationUser>(options), IAppDbContext
{
    public DbSet<Question> Questions => Set<Question>();
    public DbSet<Exam> Exams => Set<Exam>();
    public DbSet<ExamPaper> ExamPapers => Set<ExamPaper>();
    public DbSet<GradingSubmission> GradingSubmissions => Set<GradingSubmission>();

    public DbSet<Faculty> Faculties => Set<Faculty>();

    public DbSet<Department> Departments => Set<Department>();

    public DbSet<Course> Courses => Set<Course>();

    public DbSet<AuditEntry> AuditEntries => Set<AuditEntry>();

    public DbSet<Room> Rooms => Set<Room>();

    public DbSet<ExamSession> ExamSessions => Set<ExamSession>();

    public DbSet<Accommodation> Accommodations => Set<Accommodation>();

    public DbSet<ResultEntry> ResultEntries => Set<ResultEntry>();
    public DbSet<ResultChainCheckpoint> ResultChainCheckpoints => Set<ResultChainCheckpoint>();

    public DbSet<ResultPublication> ResultPublications => Set<ResultPublication>();

    public DbSet<Appeal> Appeals => Set<Appeal>();

    public DbSet<Transcript> Transcripts => Set<Transcript>();

    public DbSet<EmailMessage> EmailMessages => Set<EmailMessage>();

    public DbSet<Attempt> Attempts => Set<Attempt>();

    public DbSet<AttemptAnswer> AttemptAnswers => Set<AttemptAnswer>();

    public DbSet<ExamIntegrityPolicy> ExamIntegrityPolicies => Set<ExamIntegrityPolicy>();

    public DbSet<Domain.Settings.PortalSettings> PortalSettings => Set<Domain.Settings.PortalSettings>();

    public DbSet<IntegrityCase> IntegrityCases => Set<IntegrityCase>();

    public DbSet<IntegrityEvent> IntegrityEvents => Set<IntegrityEvent>();

    public DbSet<AttendanceRecord> AttendanceRecords => Set<AttendanceRecord>();

    public DbSet<IncidentReport> IncidentReports => Set<IncidentReport>();

    public DbSet<IntegrityDefaults> IntegrityDefaults => Set<IntegrityDefaults>();

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        // The unit tests use SQLite, which cannot compare or sort DateTimeOffset values. Storing them as
        // numbers there keeps the same queries working. SQL Server is unaffected.
        if (Database.ProviderName == "Microsoft.EntityFrameworkCore.Sqlite")
        {
            configurationBuilder.Properties<DateTimeOffset>().HaveConversion<DateTimeOffsetToBinaryConverter>();
        }
    }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        builder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
    }
}
