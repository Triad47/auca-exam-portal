using AucaExamPortal.Domain.Exams;
using AucaExamPortal.Domain.QuestionBank;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AucaExamPortal.Infrastructure.Persistence.Configurations;

public sealed class ExamSectionQuestionConfiguration : IEntityTypeConfiguration<ExamSectionQuestion>
{
    public void Configure(EntityTypeBuilder<ExamSectionQuestion> builder)
    {
        builder.HasIndex(q => new { q.ExamSectionId, q.QuestionId }).IsUnique();
        builder.HasOne<Question>().WithMany().HasForeignKey(q => q.QuestionId).OnDelete(DeleteBehavior.Restrict);
    }
}
