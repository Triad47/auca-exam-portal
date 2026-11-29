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
