using AucaExamPortal.Domain.Exams;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AucaExamPortal.Infrastructure.Persistence.Configurations;

public sealed class ExamSelectionRuleConfiguration : IEntityTypeConfiguration<ExamSelectionRule>
{
    public void Configure(EntityTypeBuilder<ExamSelectionRule> builder)
    {
        builder.Property(r => r.Topic).HasMaxLength(100);
        builder.Property(r => r.QuestionMarks).HasPrecision(12, 2);
    }
}
