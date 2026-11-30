using AucaExamPortal.Domain.Settings;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AucaExamPortal.Infrastructure.Persistence.Configurations;

internal sealed class PortalSettingsConfiguration : IEntityTypeConfiguration<PortalSettings>
{
    public void Configure(EntityTypeBuilder<PortalSettings> builder)
    {
        builder.Property(s => s.Id).ValueGeneratedNever();
        builder.Property(s => s.InstitutionName).HasMaxLength(PortalSettings.MaxInstitutionNameLength);
        builder.Property(s => s.ShortName).HasMaxLength(PortalSettings.MaxShortNameLength);
        builder.Property(s => s.AcademicYear).HasMaxLength(PortalSettings.MaxAcademicYearLength);
        builder.Property(s => s.Announcement).HasMaxLength(PortalSettings.MaxAnnouncementLength);
        builder.Property(s => s.LogoContentType).HasMaxLength(PortalSettings.MaxLogoContentTypeLength);
    }
}
