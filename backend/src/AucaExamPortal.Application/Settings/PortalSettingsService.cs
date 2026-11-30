using System.Globalization;
using AucaExamPortal.Application.Abstractions;
using AucaExamPortal.Application.Auditing;
using AucaExamPortal.Domain.Settings;
using AucaExamPortal.Domain.Users;
using Microsoft.EntityFrameworkCore;

namespace AucaExamPortal.Application.Settings;

public sealed record PortalSettingsDto(
    string InstitutionName, string ShortName, string AcademicYear, int Semester, int AppealWindowDays,
    bool EmailOnResultsPublished, bool EmailOnAppealDecided, int MinimumPasswordLength,
    string? Announcement, bool AnnouncementEnabled)
{
    // The version changes whenever the logo does, so browsers fetch the new one instead of a cached copy.
    public long LogoVersion { get; init; }

    public bool HasCustomLogo { get; init; }

    public DateTimeOffset? AppealDeadline(DateTimeOffset publishedAt) =>
        AppealWindowDays > 0 ? publishedAt.AddDays(AppealWindowDays) : null;
}

public sealed record PortalLogo(byte[] Bytes, string ContentType);

public sealed class PortalSettingsService(IAppDbContext db, ICurrentUser currentUser, AuditLog auditLog, TimeProvider clock)
{
    private const string AdminOnly = "Only an administrator can change portal settings.";

    public async Task<PortalSettingsDto> GetAsync(CancellationToken cancellationToken)
    {
        var settings = await db.PortalSettings.AsNoTracking()
            .Select(s => new
            {
                s.InstitutionName, s.ShortName, s.AcademicYear, s.Semester, s.AppealWindowDays, s.EmailOnResultsPublished,
                s.EmailOnAppealDecided, s.MinimumPasswordLength, s.Announcement, s.AnnouncementEnabled,
                HasLogo = s.LogoBytes != null, s.LogoUpdatedAt,
            })
            .SingleOrDefaultAsync(cancellationToken);
        if (settings is null)
        {
            return ToDto(PortalSettings.CreateDefault());
        }

        return new PortalSettingsDto(settings.InstitutionName, settings.ShortName, settings.AcademicYear, settings.Semester,
            settings.AppealWindowDays, settings.EmailOnResultsPublished, settings.EmailOnAppealDecided, settings.MinimumPasswordLength,
            settings.Announcement, settings.AnnouncementEnabled)
        {
            HasCustomLogo = settings.HasLogo,
            LogoVersion = settings.LogoUpdatedAt?.ToUnixTimeSeconds() ?? 0,
        };
    }

    public async Task<Result> SaveAsync(PortalSettingsDto request, CancellationToken cancellationToken)
    {
        if (!currentUser.IsInRole(Roles.Administrator)) { return Result.Failure(AdminOnly); }
        if (FindProblem(request) is { } problem) { return Result.Failure(problem); }

        var settings = await LoadOrCreateAsync(cancellationToken);
        settings.Update(request.InstitutionName, request.ShortName, request.AcademicYear, request.Semester, request.AppealWindowDays,
            request.EmailOnResultsPublished, request.EmailOnAppealDecided, request.MinimumPasswordLength,
            request.Announcement, request.AnnouncementEnabled);
        auditLog.Record("PortalSettingsChanged", nameof(PortalSettings), PortalSettings.SingletonId.ToString(CultureInfo.InvariantCulture),
            $"{request.AcademicYear} semester {request.Semester}, appeals {(request.AppealWindowDays == 0 ? "no deadline" : $"{request.AppealWindowDays} days")}, " +
            $"passwords {request.MinimumPasswordLength}+, announcement {(request.AnnouncementEnabled ? "on" : "off")}");
        await db.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }

    public async Task<PortalLogo?> GetLogoAsync(CancellationToken cancellationToken)
    {
        var logo = await db.PortalSettings.AsNoTracking().Where(s => s.LogoBytes != null)
            .Select(s => new { s.LogoBytes, s.LogoContentType }).SingleOrDefaultAsync(cancellationToken);
        return logo is null ? null : new PortalLogo(logo.LogoBytes!, logo.LogoContentType!);
    }

    public async Task<Result> SaveLogoAsync(byte[] bytes, string contentType, CancellationToken cancellationToken)
    {
        if (!currentUser.IsInRole(Roles.Administrator)) { return Result.Failure(AdminOnly); }
        if (bytes.Length == 0 || bytes.Length > PortalSettings.MaxLogoBytes)
        {
            return Result.Failure("Choose an image of at most 1 MB. A square logo of about 512 pixels is plenty.");
        }

        if (!PortalSettings.LogoContentTypes.Contains(contentType) || !LooksLike(bytes, contentType))
        {
            return Result.Failure("Choose a PNG, JPEG or WebP image.");
        }

        var settings = await LoadOrCreateAsync(cancellationToken);
        settings.SetLogo(bytes, contentType, clock.GetUtcNow());
        auditLog.Record("PortalLogoChanged", nameof(PortalSettings), PortalSettings.SingletonId.ToString(CultureInfo.InvariantCulture),
            $"{contentType}, {bytes.Length / 1024} KB");
        await db.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }

    public async Task<Result> ResetLogoAsync(CancellationToken cancellationToken)
    {
        if (!currentUser.IsInRole(Roles.Administrator)) { return Result.Failure(AdminOnly); }
        var settings = await LoadOrCreateAsync(cancellationToken);
        settings.ClearLogo(clock.GetUtcNow());
        auditLog.Record("PortalLogoChanged", nameof(PortalSettings), PortalSettings.SingletonId.ToString(CultureInfo.InvariantCulture), "Back to the AUCA logo");
        await db.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }

    private async Task<PortalSettings> LoadOrCreateAsync(CancellationToken cancellationToken)
    {
        var settings = await db.PortalSettings.SingleOrDefaultAsync(cancellationToken);
        if (settings is null)
        {
            settings = PortalSettings.CreateDefault();
            db.PortalSettings.Add(settings);
        }

        return settings;
    }

    private static string? FindProblem(PortalSettingsDto r)
    {
        if (string.IsNullOrWhiteSpace(r.InstitutionName) || r.InstitutionName.Trim().Length > PortalSettings.MaxInstitutionNameLength)
        {
            return $"Enter the institution name, up to {PortalSettings.MaxInstitutionNameLength} characters.";
        }

        if (string.IsNullOrWhiteSpace(r.ShortName) || r.ShortName.Trim().Length > PortalSettings.MaxShortNameLength)
        {
            return $"Enter a short name such as AUCA, up to {PortalSettings.MaxShortNameLength} characters.";
        }

        if (string.IsNullOrWhiteSpace(r.AcademicYear) || r.AcademicYear.Trim().Length > PortalSettings.MaxAcademicYearLength)
        {
            return "Enter the academic year, for example 2026/2027.";
        }

        if (r.Semester is < 1 or > 3) { return "Choose semester 1, 2 or 3."; }
        if (r.AppealWindowDays is < 0 or > PortalSettings.MaxAppealWindowDays)
        {
            return $"Set the appeal deadline between 0 and {PortalSettings.MaxAppealWindowDays} days. Use 0 for no deadline.";
        }

        if (r.MinimumPasswordLength is < PortalSettings.MinPasswordLength or > PortalSettings.MaxPasswordLength)
        {
            return $"Set the minimum password length between {PortalSettings.MinPasswordLength} and {PortalSettings.MaxPasswordLength}.";
        }

        if (r.Announcement?.Trim().Length > PortalSettings.MaxAnnouncementLength)
        {
            return $"Keep the announcement to {PortalSettings.MaxAnnouncementLength} characters.";
        }

        if (r.AnnouncementEnabled && string.IsNullOrWhiteSpace(r.Announcement))
        {
            return "Write the announcement before turning it on.";
        }

        return null;
    }

    // Checks the file's first bytes, so a renamed file of another kind is refused.
    private static bool LooksLike(byte[] bytes, string contentType) => contentType switch
    {
        "image/png" => bytes.Length > 8 && bytes[0] == 0x89 && bytes[1] == 0x50 && bytes[2] == 0x4E && bytes[3] == 0x47,
        "image/jpeg" => bytes.Length > 3 && bytes[0] == 0xFF && bytes[1] == 0xD8 && bytes[2] == 0xFF,
        "image/webp" => bytes.Length > 12 && bytes[0] == 0x52 && bytes[1] == 0x49 && bytes[2] == 0x46 && bytes[3] == 0x46
            && bytes[8] == 0x57 && bytes[9] == 0x45 && bytes[10] == 0x42 && bytes[11] == 0x50,
        _ => false,
    };

    private static PortalSettingsDto ToDto(PortalSettings s) => new(s.InstitutionName, s.ShortName, s.AcademicYear, s.Semester,
        s.AppealWindowDays, s.EmailOnResultsPublished, s.EmailOnAppealDecided, s.MinimumPasswordLength, s.Announcement, s.AnnouncementEnabled);
}
