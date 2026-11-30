using AucaExamPortal.Domain.Exams;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AucaExamPortal.Infrastructure.Persistence.Configurations;

public sealed class ExamSectionConfiguration : IEntityTypeConfiguration<ExamSection>
{
    public void Configure(EntityTypeBuilder<ExamSection> builder)
    {
        builder.Property(s => s.Title).HasMaxLength(150);
        builder.HasIndex(s => new { s.ExamId, s.DisplayOrder });
        builder.HasMany(s => s.Rules).WithOne().HasForeignKey(r => r.ExamSectionId).OnDelete(DeleteBehavior.Cascade);
        builder.HasMany(s => s.Questions).WithOne().HasForeignKey(q => q.ExamSectionId).OnDelete(DeleteBehavior.Cascade);
    }
}
