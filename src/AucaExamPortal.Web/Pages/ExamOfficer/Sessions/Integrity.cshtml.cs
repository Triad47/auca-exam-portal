using AucaExamPortal.Application.Integrity;
using AucaExamPortal.Application.Scheduling;
using AucaExamPortal.Domain.Integrity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace AucaExamPortal.Web.Pages.ExamOfficer.Sessions;

public sealed class IntegrityModel(ScheduleService scheduleService, IntegrityService integrityService) : PageModel
{
    public static readonly IntegrityPresetLevel[] Levels = [IntegrityPresetLevel.Low, IntegrityPresetLevel.Medium, IntegrityPresetLevel.High];

    public SessionDetailsDto Session { get; private set; } = null!;

    public IntegrityPolicyDto Policy { get; private set; } = null!;

    [BindProperty]
    public InputModel Input { get; set; } = new();

    public async Task<IActionResult> OnGetAsync(int id, CancellationToken cancellationToken)
    {
        if (!await LoadAsync(id, cancellationToken))
        {
            return NotFound();
        }

        Input = new InputModel
        {
            PresetLevel = Levels.Contains(Policy.PresetLevel) ? Policy.PresetLevel : IntegrityPresetLevel.Medium,
            AllowedIpRange = Policy.AllowedIpRange,
        };
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(int id, CancellationToken cancellationToken)
    {
        var saved = await integrityService.ConfigurePolicyAsync(
            new ConfigurePolicyRequest(id, Input.PresetLevel, AllowedIpRange: Input.AllowedIpRange), cancellationToken);
        if (!saved.Succeeded)
        {
            ModelState.AddModelError(string.Empty, saved.Error!);
            return await LoadAsync(id, cancellationToken) ? Page() : NotFound();
        }

        TempData["StatusMessage"] = "Integrity settings saved.";
        return RedirectToPage("Details", new { id });
    }

    private async Task<bool> LoadAsync(int id, CancellationToken cancellationToken)
    {
        var session = await scheduleService.GetSessionAsync(id, cancellationToken);
        var policy = await integrityService.GetPolicyForSessionAsync(id, cancellationToken);
        if (session is null || policy is null)
        {
            return false;
        }

        Session = session;
        Policy = policy;
        return true;
    }

    public sealed class InputModel
    {
        public IntegrityPresetLevel PresetLevel { get; set; }

        public string? AllowedIpRange { get; set; }
    }
}
