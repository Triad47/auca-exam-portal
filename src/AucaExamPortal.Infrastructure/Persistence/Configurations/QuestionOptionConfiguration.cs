using AucaExamPortal.Domain.QuestionBank;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AucaExamPortal.Infrastructure.Persistence.Configurations;

public sealed class QuestionOptionConfiguration : IEntityTypeConfiguration<QuestionOption>
{
    public void Configure(EntityTypeBuilder<QuestionOption> builder)
    {
        builder.Property(o => o.Text).HasMaxLength(Question.MaxTextLength);
        builder.HasIndex(o => new { o.QuestionId, o.DisplayOrder });
    }
}
