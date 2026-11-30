using AucaExamPortal.Domain.Grading;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AucaExamPortal.Infrastructure.Persistence.Configurations;

public sealed class QuestionGradeConfiguration : IEntityTypeConfiguration<QuestionGrade>
{
    public void Configure(EntityTypeBuilder<QuestionGrade> builder)
    {
        builder.Property(g => g.Score).HasPrecision(12, 2);
        builder.Property(g => g.MaxScore).HasPrecision(12, 2);
        builder.Property(g => g.Feedback).HasMaxLength(2000);
        builder.HasIndex(g => new { g.GradingSubmissionId, g.PaperQuestionId }).IsUnique();
        builder.HasIndex(g => g.Score);
    }
}
