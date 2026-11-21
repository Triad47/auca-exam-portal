using AucaExamPortal.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AucaExamPortal.Infrastructure.Persistence.Configurations;

internal sealed class ApplicationUserConfiguration : IEntityTypeConfiguration<ApplicationUser>
{
    public void Configure(EntityTypeBuilder<ApplicationUser> builder)
    {
        builder.Property(u => u.FullName).HasMaxLength(ApplicationUser.MaxFullNameLength);
        builder.Property(u => u.StudentNumber).HasMaxLength(ApplicationUser.MaxStudentNumberLength);
        builder.HasIndex(u => u.StudentNumber).IsUnique();
    }
}
