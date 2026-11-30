using AucaExamPortal.Domain.Academic;
using AucaExamPortal.Domain.QuestionBank;
using AucaExamPortal.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AucaExamPortal.Infrastructure.Persistence.Configurations;

public sealed class QuestionConfiguration : IEntityTypeConfiguration<Question>
{
    public void Configure(EntityTypeBuilder<Question> builder)
    {
        builder.Property(q => q.Text).HasMaxLength(Question.MaxTextLength);
        builder.Property(q => q.Topic).HasMaxLength(Question.MaxTopicLength);
        builder.Property(q => q.Marks).HasPrecision(12, 2);
        // Numeric answers and tolerances need more than two decimals, for example 3.14159 within 0.001.
        builder.Property(q => q.NumericAnswer).HasPrecision(18, 6);
        builder.Property(q => q.NumericTolerance).HasPrecision(18, 6);
        builder.Property(q => q.ReturnComment).HasMaxLength(2000);
        builder.Property(q => q.MarkingGuidance).HasMaxLength(Question.MaxTextLength);
        builder.Property(q => q.Status).IsConcurrencyToken();
        builder.HasOne<Course>().WithMany().HasForeignKey(q => q.CourseId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<ApplicationUser>().WithMany().HasForeignKey(q => q.CreatedById).OnDelete(DeleteBehavior.Restrict);
        builder.HasMany(q => q.Options).WithOne().HasForeignKey(o => o.QuestionId).OnDelete(DeleteBehavior.Cascade);
        builder.HasMany(q => q.AcceptedAnswers).WithOne().HasForeignKey(a => a.QuestionId).OnDelete(DeleteBehavior.Cascade);
        builder.HasMany(q => q.Rubric).WithOne().HasForeignKey(c => c.QuestionId).OnDelete(DeleteBehavior.Cascade);
        builder.HasIndex(q => new { q.CourseId, q.Status, q.Topic, q.Difficulty });
        builder.HasIndex(q => q.Status);
    }
}
