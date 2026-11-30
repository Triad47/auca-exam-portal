namespace AucaExamPortal.Domain.Settings;

// Portal wide settings chosen by the administrator. There is only ever one row; until it exists the defaults apply.
public sealed class PortalSettings
{
    public const int SingletonId = 1;
    public const int MaxInstitutionNameLength = 150;
    public const int MaxShortNameLength = 20;
    public const int MaxAcademicYearLength = 20;
    public const int MaxAnnouncementLength = 300;
    public const int MaxAppealWindowDays = 90;
    public const int MinPasswordLength = 8;
    public const int MaxPasswordLength = 64;
    public const int MaxLogoBytes = 1024 * 1024;
    public const int MaxLogoContentTypeLength = 50;

    public static readonly IReadOnlyList<string> LogoContentTypes = ["image/png", "image/jpeg", "image/webp"];

    private PortalSettings()
    {
        InstitutionName = string.Empty;
        ShortName = string.Empty;
        AcademicYear = string.Empty;
    }

    public static PortalSettings CreateDefault() => new()
    {
        Id = SingletonId,
        InstitutionName = "Adventist University of Central Africa",
        ShortName = "AUCA",
        AcademicYear = "2026/2027",
        Semester = 1,
        AppealWindowDays = 0,
        EmailOnResultsPublished = true,
        EmailOnAppealDecided = true,
        MinimumPasswordLength = MinPasswordLength,
    };

    public int Id { get; private set; }

    public string InstitutionName { get; private set; }

    public string ShortName { get; private set; }

    public string AcademicYear { get; private set; }

    public int Semester { get; private set; }

    // Days a student has to appeal after results are published. Zero means no deadline.
    public int AppealWindowDays { get; private set; }

    public bool EmailOnResultsPublished { get; private set; }

    public bool EmailOnAppealDecided { get; private set; }

    public int MinimumPasswordLength { get; private set; }

    public string? Announcement { get; private set; }

    public bool AnnouncementEnabled { get; private set; }

    public byte[]? LogoBytes { get; private set; }

    public string? LogoContentType { get; private set; }

    public DateTimeOffset? LogoUpdatedAt { get; private set; }

    public void Update(
        string institutionName, string shortName, string academicYear, int semester, int appealWindowDays,
        bool emailOnResultsPublished, bool emailOnAppealDecided, int minimumPasswordLength,
        string? announcement, bool announcementEnabled)
    {
        institutionName = Required(institutionName, MaxInstitutionNameLength, nameof(institutionName));
        shortName = Required(shortName, MaxShortNameLength, nameof(shortName));
        academicYear = Required(academicYear, MaxAcademicYearLength, nameof(academicYear));
        ArgumentOutOfRangeException.ThrowIfLessThan(semester, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(semester, 3);
        ArgumentOutOfRangeException.ThrowIfNegative(appealWindowDays);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(appealWindowDays, MaxAppealWindowDays);
        ArgumentOutOfRangeException.ThrowIfLessThan(minimumPasswordLength, MinPasswordLength);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(minimumPasswordLength, MaxPasswordLength);
        announcement = string.IsNullOrWhiteSpace(announcement) ? null : announcement.Trim();
        if (announcement?.Length > MaxAnnouncementLength)
        {
            throw new ArgumentException($"The announcement can be at most {MaxAnnouncementLength} characters.", nameof(announcement));
        }

        if (announcementEnabled && announcement is null)
        {
            throw new ArgumentException("Write the announcement before showing it.", nameof(announcement));
        }

        InstitutionName = institutionName;
        ShortName = shortName;
        AcademicYear = academicYear;
        Semester = semester;
        AppealWindowDays = appealWindowDays;
        EmailOnResultsPublished = emailOnResultsPublished;
        EmailOnAppealDecided = emailOnAppealDecided;
        MinimumPasswordLength = minimumPasswordLength;
        Announcement = announcement;
        AnnouncementEnabled = announcementEnabled;
    }

    public void SetLogo(byte[] bytes, string contentType, DateTimeOffset updatedAt)
    {
        ArgumentNullException.ThrowIfNull(bytes);
        if (bytes.Length == 0 || bytes.Length > MaxLogoBytes)
        {
            throw new ArgumentException("The logo must be at most 1 MB.", nameof(bytes));
        }

        if (!LogoContentTypes.Contains(contentType))
        {
            throw new ArgumentException("The logo must be a PNG, JPEG or WebP image.", nameof(contentType));
        }

        LogoBytes = bytes;
        LogoContentType = contentType;
        LogoUpdatedAt = updatedAt;
    }

    public void ClearLogo(DateTimeOffset updatedAt)
    {
        LogoBytes = null;
        LogoContentType = null;
        LogoUpdatedAt = updatedAt;
    }

    private static string Required(string value, int maxLength, string name)
    {
        var trimmed = value?.Trim() ?? string.Empty;
        if (trimmed.Length == 0 || trimmed.Length > maxLength)
        {
            throw new ArgumentException($"Enter a value of at most {maxLength} characters.", name);
        }

        return trimmed;
    }
}
