using AucaExamPortal.Domain.Academic;
using AucaExamPortal.Domain.Exams;
using AucaExamPortal.Domain.Scheduling;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AucaExamPortal.Infrastructure.Persistence.Configurations;

public sealed class ExamConfiguration : IEntityTypeConfiguration<Exam>
{
    public void Configure(EntityTypeBuilder<Exam> builder)
    {
        builder.Property(e => e.Title).HasMaxLength(150);
        builder.Property(e => e.Version).IsConcurrencyToken();
        builder.HasIndex(e => e.ExamSessionId).IsUnique();
        builder.HasIndex(e => e.PublishedAt);
        builder.HasOne<ExamSession>().WithMany().HasForeignKey(e => e.ExamSessionId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Course>().WithMany().HasForeignKey(e => e.CourseId).OnDelete(DeleteBehavior.Restrict);
        builder.HasMany(e => e.Sections).WithOne().HasForeignKey(s => s.ExamId).OnDelete(DeleteBehavior.Cascade);
    }
}
