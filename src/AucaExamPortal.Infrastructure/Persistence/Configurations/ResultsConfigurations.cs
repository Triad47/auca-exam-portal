using AucaExamPortal.Domain.Results;
using AucaExamPortal.Domain.Scheduling;
using AucaExamPortal.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AucaExamPortal.Infrastructure.Persistence.Configurations;

internal sealed class ResultEntryConfiguration : IEntityTypeConfiguration<ResultEntry>
{
    private const int HashLength = 64;

    public void Configure(EntityTypeBuilder<ResultEntry> builder)
    {
        builder.Property(r => r.Score).HasPrecision(7, 2);
        builder.Property(r => r.MaxScore).HasPrecision(7, 2);
        builder.Property(r => r.Reason).HasMaxLength(ResultEntry.MaxReasonLength);
        builder.Property(r => r.PreviousHash).HasMaxLength(HashLength).IsFixedLength();
        builder.Property(r => r.Hash).HasMaxLength(HashLength).IsFixedLength();

        // Each hash can be the predecessor of only one entry. If two results are recorded at the same
        // moment, the second insert fails instead of silently forking the chain, and the service retries.
        builder.HasIndex(r => r.PreviousHash).IsUnique();
        builder.HasIndex(r => r.Hash).IsUnique();
        builder.HasIndex(r => new { r.ExamSessionId, r.StudentId });
        builder.HasIndex(r => r.StudentId);

        builder.HasOne<ExamSession>().WithMany().HasForeignKey(r => r.ExamSessionId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<ApplicationUser>().WithMany().HasForeignKey(r => r.StudentId).OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class ResultPublicationConfiguration : IEntityTypeConfiguration<ResultPublication>
{
    public void Configure(EntityTypeBuilder<ResultPublication> builder)
    {
        builder.HasKey(p => p.ExamSessionId);
        builder.HasOne<ExamSession>().WithOne().HasForeignKey<ResultPublication>(p => p.ExamSessionId).OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class AppealConfiguration : IEntityTypeConfiguration<Appeal>
{
    public void Configure(EntityTypeBuilder<Appeal> builder)
    {
        builder.Property(a => a.Reason).HasMaxLength(Appeal.MaxReasonLength);
        builder.Property(a => a.Response).HasMaxLength(Appeal.MaxResponseLength);
        builder.Property(a => a.Status).HasConversion<string>().HasMaxLength(20);
        builder.HasIndex(a => new { a.ExamSessionId, a.StudentId });
        builder.HasIndex(a => a.Status);
        builder.HasOne<ExamSession>().WithMany().HasForeignKey(a => a.ExamSessionId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<ApplicationUser>().WithMany().HasForeignKey(a => a.StudentId).OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class TranscriptConfiguration : IEntityTypeConfiguration<Transcript>
{
    public void Configure(EntityTypeBuilder<Transcript> builder)
    {
        builder.Property(t => t.VerificationCode).HasMaxLength(Transcript.CodeLength).IsFixedLength();
        builder.HasIndex(t => t.VerificationCode).IsUnique();
        builder.HasIndex(t => t.StudentId);
        builder.HasOne<ApplicationUser>().WithMany().HasForeignKey(t => t.StudentId).OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class TranscriptLineConfiguration : IEntityTypeConfiguration<TranscriptLine>
{
    public void Configure(EntityTypeBuilder<TranscriptLine> builder)
    {
        builder.HasKey(l => new { l.TranscriptId, l.ResultEntryId });
        builder.Property(l => l.ResultHash).HasMaxLength(64).IsFixedLength();
        builder.HasOne<Transcript>().WithMany(t => t.Lines).HasForeignKey(l => l.TranscriptId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<ResultEntry>().WithMany().HasForeignKey(l => l.ResultEntryId).OnDelete(DeleteBehavior.Restrict);
    }
}
