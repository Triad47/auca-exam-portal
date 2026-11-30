using AucaExamPortal.Domain.Exams;
using AucaExamPortal.Domain.Grading;
using AucaExamPortal.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AucaExamPortal.Infrastructure.Persistence.Configurations;

public sealed class GradingSubmissionConfiguration : IEntityTypeConfiguration<GradingSubmission>
{
    public void Configure(EntityTypeBuilder<GradingSubmission> builder)
    {
        builder.Property(s => s.Id).ValueGeneratedNever();
        builder.Property(s => s.Version).IsConcurrencyToken();
        builder.HasOne<ExamPaper>().WithOne().HasForeignKey<GradingSubmission>(s => s.Id).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<ApplicationUser>().WithMany().HasForeignKey(s => s.StudentId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(s => new { s.CourseId, s.RecordedAt, s.SubmittedAt });
        builder.HasIndex(s => s.ExamSessionId);
        builder.HasMany(s => s.Grades).WithOne().HasForeignKey(g => g.GradingSubmissionId).OnDelete(DeleteBehavior.Restrict);
    }
}
