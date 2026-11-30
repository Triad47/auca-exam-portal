using AucaExamPortal.Domain.QuestionBank;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AucaExamPortal.Infrastructure.Persistence.Configurations;

public sealed class QuestionRubricCriterionConfiguration : IEntityTypeConfiguration<QuestionRubricCriterion>
{
    public void Configure(EntityTypeBuilder<QuestionRubricCriterion> builder)
    {
        builder.Property(c => c.Description).HasMaxLength(1000);
        builder.Property(c => c.Marks).HasPrecision(12, 2);
        builder.HasIndex(c => new { c.QuestionId, c.DisplayOrder });
    }
}
