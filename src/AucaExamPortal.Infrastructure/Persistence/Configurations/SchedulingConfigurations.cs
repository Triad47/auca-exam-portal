using AucaExamPortal.Domain.Scheduling;
using AucaExamPortal.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AucaExamPortal.Infrastructure.Persistence.Configurations;

internal sealed class RoomConfiguration : IEntityTypeConfiguration<Room>
{
    public void Configure(EntityTypeBuilder<Room> builder)
    {
        builder.Property(r => r.Name).HasMaxLength(Room.MaxNameLength);
        builder.HasIndex(r => r.Name).IsUnique();
    }
}

internal sealed class ExamSessionConfiguration : IEntityTypeConfiguration<ExamSession>
{
    public void Configure(EntityTypeBuilder<ExamSession> builder)
    {
        builder.Property(s => s.Title).HasMaxLength(ExamSession.MaxTitleLength);
        builder.HasIndex(s => new { s.RoomId, s.StartsAt });
        builder.HasIndex(s => new { s.CourseId, s.StartsAt });
        builder.HasIndex(s => s.StartsAt);
        builder.HasOne(s => s.Course).WithMany().HasForeignKey(s => s.CourseId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(s => s.Room).WithMany().HasForeignKey(s => s.RoomId).OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class SessionInvigilatorConfiguration : IEntityTypeConfiguration<SessionInvigilator>
{
    public void Configure(EntityTypeBuilder<SessionInvigilator> builder)
    {
        builder.HasKey(i => new { i.ExamSessionId, i.InvigilatorId });
        builder.HasIndex(i => i.InvigilatorId);
        builder.HasOne<ExamSession>()
            .WithMany(s => s.Invigilators)
            .HasForeignKey(i => i.ExamSessionId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<ApplicationUser>().WithMany().HasForeignKey(i => i.InvigilatorId).OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class AccommodationConfiguration : IEntityTypeConfiguration<Accommodation>
{
    public void Configure(EntityTypeBuilder<Accommodation> builder)
    {
        builder.HasKey(a => a.StudentId);
        builder.Property(a => a.Note).HasMaxLength(Accommodation.MaxNoteLength);
        builder.HasOne<ApplicationUser>().WithOne().HasForeignKey<Accommodation>(a => a.StudentId).OnDelete(DeleteBehavior.Restrict);
    }
}
