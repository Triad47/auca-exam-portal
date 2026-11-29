using AucaExamPortal.Domain.Attempts;
using AucaExamPortal.Domain.Exams;
using AucaExamPortal.Domain.Scheduling;
using AucaExamPortal.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AucaExamPortal.Infrastructure.Persistence.Configurations;

internal sealed class AttemptConfiguration : IEntityTypeConfiguration<Attempt>
{
    public void Configure(EntityTypeBuilder<Attempt> builder)
    {
        builder.Property(a => a.StudentId).IsRequired();
        builder.Property(a => a.SessionToken).HasMaxLength(Attempt.MaxSessionTokenLength).IsRequired();
        builder.Property(a => a.SubmissionReference).HasMaxLength(Attempt.MaxSubmissionReferenceLength);
        builder.Property(a => a.IpAddress).HasMaxLength(Attempt.MaxIpAddressLength);
        builder.Property(a => a.Status).HasConversion<string>().HasMaxLength(30);

        builder.HasIndex(a => new { a.ExamSessionId, a.StudentId }).IsUnique();
        builder.HasIndex(a => a.StudentId);
        builder.HasIndex(a => a.ExamSessionId);
        builder.HasIndex(a => a.SubmissionReference);

        builder.HasOne<ExamSession>().WithMany().HasForeignKey(a => a.ExamSessionId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<ApplicationUser>().WithMany().HasForeignKey(a => a.StudentId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<ExamPaper>().WithOne().HasForeignKey<Attempt>(a => a.PaperId).OnDelete(DeleteBehavior.Restrict);
        builder.HasMany(a => a.Answers).WithOne(ans => ans.Attempt).HasForeignKey(ans => ans.AttemptId).OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class AttemptAnswerConfiguration : IEntityTypeConfiguration<AttemptAnswer>
{
    public void Configure(EntityTypeBuilder<AttemptAnswer> builder)
    {
        builder.HasIndex(ans => new { ans.AttemptId, ans.QuestionId }).IsUnique();
        builder.HasOne(ans => ans.Attempt).WithMany(a => a.Answers).HasForeignKey(ans => ans.AttemptId).OnDelete(DeleteBehavior.Cascade);
    }
}
