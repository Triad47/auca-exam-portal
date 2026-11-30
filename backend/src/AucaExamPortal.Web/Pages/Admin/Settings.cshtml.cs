using System.ComponentModel.DataAnnotations;
using AucaExamPortal.Application.Integrity;
using AucaExamPortal.Application.Settings;
using AucaExamPortal.Domain.Integrity;
using AucaExamPortal.Domain.Settings;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace AucaExamPortal.Web.Pages.Admin;

public sealed class SettingsModel(IntegrityDefaultsService defaultsService, PortalSettingsService portalSettings) : PageModel
{
    [BindProperty]
    public InputModel Input { get; set; } = new();

    public PortalSettingsDto Portal { get; private set; } = null!;

    public string LogoUrl => Portal.HasCustomLogo ? $"/branding/logo?v={Portal.LogoVersion}" : "/images/auca-logo-256.png";

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        await LoadAsync(cancellationToken);
        var defaults = await defaultsService.GetAsync(cancellationToken);
        Input = new InputModel
        {
            DefaultPreset = defaults.DefaultPreset,
            CampusNetworkRange = defaults.CampusNetworkRange,
            InstitutionName = Portal.InstitutionName,
            ShortName = Portal.ShortName,
            AcademicYear = Portal.AcademicYear,
            Semester = Portal.Semester,
            AppealWindowDays = Portal.AppealWindowDays,
            EmailOnResultsPublished = Portal.EmailOnResultsPublished,
            EmailOnAppealDecided = Portal.EmailOnAppealDecided,
            MinimumPasswordLength = Portal.MinimumPasswordLength,
            Announcement = Portal.Announcement,
            AnnouncementEnabled = Portal.AnnouncementEnabled,
        };
    }

    public async Task<IActionResult> OnPostAsync(CancellationToken cancellationToken)
    {
        await LoadAsync(cancellationToken);
        if (!ModelState.IsValid)
        {
            return Page();
        }

        var integrity = await defaultsService.SaveAsync(new IntegrityDefaultsDto(Input.DefaultPreset!.Value, Input.CampusNetworkRange), cancellationToken);
        var portal = integrity.Succeeded
            ? await portalSettings.SaveAsync(new PortalSettingsDto(Input.InstitutionName, Input.ShortName, Input.AcademicYear, Input.Semester,
                Input.AppealWindowDays, Input.EmailOnResultsPublished, Input.EmailOnAppealDecided, Input.MinimumPasswordLength,
                Input.Announcement, Input.AnnouncementEnabled), cancellationToken)
            : integrity;
        if (!portal.Succeeded)
        {
            ModelState.AddModelError(string.Empty, portal.Error!);
            return Page();
        }

        TempData["StatusMessage"] = "Settings saved. They apply from the next page anyone opens.";
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostLogoAsync(IFormFile? logo, CancellationToken cancellationToken)
    {
        if (logo is null || logo.Length == 0)
        {
            return await FailAsync("Choose an image file for the logo.", cancellationToken);
        }

        if (logo.Length > PortalSettings.MaxLogoBytes)
        {
            return await FailAsync("Choose an image of at most 1 MB. A square logo of about 512 pixels is plenty.", cancellationToken);
        }

        using var stream = new MemoryStream();
        await logo.CopyToAsync(stream, cancellationToken);
        var saved = await portalSettings.SaveLogoAsync(stream.ToArray(), logo.ContentType, cancellationToken);
        if (!saved.Succeeded)
        {
            return await FailAsync(saved.Error!, cancellationToken);
        }

        TempData["StatusMessage"] = "Logo updated. It now shows in the menu, on the sign-in page and in browser tabs.";
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostResetLogoAsync(CancellationToken cancellationToken)
    {
        var reset = await portalSettings.ResetLogoAsync(cancellationToken);
        if (!reset.Succeeded)
        {
            return await FailAsync(reset.Error!, cancellationToken);
        }

        TempData["StatusMessage"] = "The AUCA logo is back.";
        return RedirectToPage();
    }

    private async Task<IActionResult> FailAsync(string error, CancellationToken cancellationToken)
    {
        await OnGetAsync(cancellationToken);
        ModelState.AddModelError(string.Empty, error);
        return Page();
    }

    private async Task LoadAsync(CancellationToken cancellationToken) => Portal = await portalSettings.GetAsync(cancellationToken);

    public sealed class InputModel
    {
        [Required(ErrorMessage = "Choose the default integrity level.")]
        public IntegrityPresetLevel? DefaultPreset { get; set; }

        [StringLength(ExamIntegrityPolicy.MaxAllowedIpRangeLength, ErrorMessage = "Keep the network range short, for example 10.20.0.0/16.")]
        public string? CampusNetworkRange { get; set; }

        [Required(ErrorMessage = "Enter the institution name.")]
        [StringLength(PortalSettings.MaxInstitutionNameLength, ErrorMessage = "Keep the institution name to 150 characters.")]
        public string InstitutionName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Enter a short name such as AUCA.")]
        [StringLength(PortalSettings.MaxShortNameLength, ErrorMessage = "Keep the short name to 20 characters.")]
        public string ShortName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Enter the academic year, for example 2026/2027.")]
        [StringLength(PortalSettings.MaxAcademicYearLength, ErrorMessage = "Keep the academic year to 20 characters.")]
        public string AcademicYear { get; set; } = string.Empty;

        [Range(1, 3, ErrorMessage = "Choose semester 1, 2 or 3.")]
        public int Semester { get; set; } = 1;

        [Range(0, PortalSettings.MaxAppealWindowDays, ErrorMessage = "Enter between 0 and 90 days. Use 0 for no deadline.")]
        public int AppealWindowDays { get; set; }

        public bool EmailOnResultsPublished { get; set; }

        public bool EmailOnAppealDecided { get; set; }

        [Range(PortalSettings.MinPasswordLength, PortalSettings.MaxPasswordLength, ErrorMessage = "Enter a length between 8 and 64.")]
        public int MinimumPasswordLength { get; set; } = PortalSettings.MinPasswordLength;

        [StringLength(PortalSettings.MaxAnnouncementLength, ErrorMessage = "Keep the announcement to 300 characters.")]
        public string? Announcement { get; set; }

        public bool AnnouncementEnabled { get; set; }
    }
}
