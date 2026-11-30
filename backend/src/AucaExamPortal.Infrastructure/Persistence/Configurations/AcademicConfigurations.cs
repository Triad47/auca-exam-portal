using AucaExamPortal.Domain.Academic;
using AucaExamPortal.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AucaExamPortal.Infrastructure.Persistence.Configurations;

internal sealed class FacultyConfiguration : IEntityTypeConfiguration<Faculty>
{
    public void Configure(EntityTypeBuilder<Faculty> builder)
    {
        builder.Property(f => f.Name).HasMaxLength(150);
        builder.HasIndex(f => f.Name).IsUnique();
    }
}

internal sealed class DepartmentConfiguration : IEntityTypeConfiguration<Department>
{
    public void Configure(EntityTypeBuilder<Department> builder)
    {
        builder.Property(d => d.Name).HasMaxLength(150);
        builder.HasIndex(d => new { d.FacultyId, d.Name }).IsUnique();
        builder.HasOne(d => d.Faculty)
            .WithMany(f => f.Departments)
            .HasForeignKey(d => d.FacultyId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class CourseConfiguration : IEntityTypeConfiguration<Course>
{
    public void Configure(EntityTypeBuilder<Course> builder)
    {
        builder.Property(c => c.Code).HasMaxLength(Course.MaxCodeLength);
        builder.Property(c => c.Title).HasMaxLength(Course.MaxTitleLength);
        builder.HasIndex(c => c.Code).IsUnique();
        builder.HasOne(c => c.Department)
            .WithMany(d => d.Courses)
            .HasForeignKey(c => c.DepartmentId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class CourseLecturerConfiguration : IEntityTypeConfiguration<CourseLecturer>
{
    public void Configure(EntityTypeBuilder<CourseLecturer> builder)
    {
        builder.HasKey(cl => new { cl.CourseId, cl.LecturerId });
        builder.HasIndex(cl => cl.LecturerId);
        builder.HasOne<Course>()
            .WithMany(c => c.Lecturers)
            .HasForeignKey(cl => cl.CourseId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(cl => cl.LecturerId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class EnrollmentConfiguration : IEntityTypeConfiguration<Enrollment>
{
    public void Configure(EntityTypeBuilder<Enrollment> builder)
    {
        builder.HasKey(e => new { e.CourseId, e.StudentId });
        builder.HasIndex(e => e.StudentId);
        builder.HasOne<Course>()
            .WithMany(c => c.Enrollments)
            .HasForeignKey(e => e.CourseId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(e => e.StudentId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
