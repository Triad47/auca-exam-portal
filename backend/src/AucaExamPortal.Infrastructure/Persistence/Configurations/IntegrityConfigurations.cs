using AucaExamPortal.Domain.Attempts;
using AucaExamPortal.Domain.Integrity;
using AucaExamPortal.Domain.Scheduling;
using AucaExamPortal.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AucaExamPortal.Infrastructure.Persistence.Configurations;

internal sealed class ExamIntegrityPolicyConfiguration : IEntityTypeConfiguration<ExamIntegrityPolicy>
{
    public void Configure(EntityTypeBuilder<ExamIntegrityPolicy> builder)
    {
        builder.Property(p => p.PresetLevel).HasConversion<string>().HasMaxLength(20);
        builder.Property(p => p.AllowedIpRange).HasMaxLength(ExamIntegrityPolicy.MaxAllowedIpRangeLength);

        builder.HasIndex(p => p.ExamSessionId).IsUnique();

        builder.HasOne<ExamSession>().WithMany().HasForeignKey(p => p.ExamSessionId).OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class IntegrityEventConfiguration : IEntityTypeConfiguration<IntegrityEvent>
{
    public void Configure(EntityTypeBuilder<IntegrityEvent> builder)
    {
        builder.Property(e => e.StudentId).IsRequired();
        builder.Property(e => e.EventType).HasConversion<string>().HasMaxLength(30);
        builder.Property(e => e.Details).HasMaxLength(IntegrityEvent.MaxDetailsLength).IsRequired();
        builder.Property(e => e.ReviewNotes).HasMaxLength(IntegrityEvent.MaxReviewNotesLength);

        builder.HasIndex(e => new { e.ExamSessionId, e.Timestamp });
        builder.HasIndex(e => new { e.AttemptId, e.Timestamp });
        builder.HasIndex(e => e.StudentId);
        builder.HasIndex(e => e.Reviewed);

        builder.HasOne<ExamSession>().WithMany().HasForeignKey(e => e.ExamSessionId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<ApplicationUser>().WithMany().HasForeignKey(e => e.StudentId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Attempt>().WithMany().HasForeignKey(e => e.AttemptId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<ApplicationUser>().WithMany().HasForeignKey(e => e.ReviewedById).OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class AttendanceRecordConfiguration : IEntityTypeConfiguration<AttendanceRecord>
{
    public void Configure(EntityTypeBuilder<AttendanceRecord> builder)
    {
        builder.Property(a => a.StudentId).IsRequired();
        builder.Property(a => a.MarkedById).IsRequired();
        builder.Property(a => a.Status).HasConversion<string>().HasMaxLength(20);

        builder.HasIndex(a => new { a.ExamSessionId, a.StudentId }).IsUnique();

        builder.HasOne<ExamSession>().WithMany().HasForeignKey(a => a.ExamSessionId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<ApplicationUser>().WithMany().HasForeignKey(a => a.StudentId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<ApplicationUser>().WithMany().HasForeignKey(a => a.MarkedById).OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class IncidentReportConfiguration : IEntityTypeConfiguration<IncidentReport>
{
    public void Configure(EntityTypeBuilder<IncidentReport> builder)
    {
        builder.Property(i => i.ReportedById).IsRequired();
        builder.Property(i => i.Category).HasConversion<string>().HasMaxLength(30);
        builder.Property(i => i.Description).HasMaxLength(IncidentReport.MaxDescriptionLength).IsRequired();

        builder.HasIndex(i => new { i.ExamSessionId, i.OccurredAt });

        builder.HasOne<ExamSession>().WithMany().HasForeignKey(i => i.ExamSessionId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<ApplicationUser>().WithMany().HasForeignKey(i => i.StudentId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<ApplicationUser>().WithMany().HasForeignKey(i => i.ReportedById).OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class IntegrityDefaultsConfiguration : IEntityTypeConfiguration<IntegrityDefaults>
{
    public void Configure(EntityTypeBuilder<IntegrityDefaults> builder)
    {
        builder.Property(d => d.Id).ValueGeneratedNever();
        builder.Property(d => d.DefaultPreset).HasConversion<string>().HasMaxLength(20);
        builder.Property(d => d.CampusNetworkRange).HasMaxLength(ExamIntegrityPolicy.MaxAllowedIpRangeLength);
    }
}

internal sealed class IntegrityCaseConfiguration : IEntityTypeConfiguration<IntegrityCase>
{
    public void Configure(EntityTypeBuilder<IntegrityCase> builder)
    {
        builder.Property(c => c.Notes).HasMaxLength(IntegrityCase.MaxNotesLength).IsRequired();
        builder.Property(c => c.Outcome).HasConversion<string>().HasMaxLength(20);

        // One decision per student per exam. Changing it later updates the row; the audit log keeps every version.
        builder.HasIndex(c => new { c.ExamSessionId, c.StudentId }).IsUnique();

        builder.HasOne<ExamSession>().WithMany().HasForeignKey(c => c.ExamSessionId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<ApplicationUser>().WithMany().HasForeignKey(c => c.StudentId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<ApplicationUser>().WithMany().HasForeignKey(c => c.DecidedById).OnDelete(DeleteBehavior.Restrict);
    }
}
