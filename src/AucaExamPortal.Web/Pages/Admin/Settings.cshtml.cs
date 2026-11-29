using System.ComponentModel.DataAnnotations;
using AucaExamPortal.Application.Integrity;
using AucaExamPortal.Domain.Integrity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace AucaExamPortal.Web.Pages.Admin;

public sealed class SettingsModel(IntegrityDefaultsService defaultsService) : PageModel
{
    [BindProperty]
    public InputModel Input { get; set; } = new();

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        var current = await defaultsService.GetAsync(cancellationToken);
        Input = new InputModel { DefaultPreset = current.DefaultPreset, CampusNetworkRange = current.CampusNetworkRange };
    }

    public async Task<IActionResult> OnPostAsync(CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return Page();
        }

        var saved = await defaultsService.SaveAsync(new IntegrityDefaultsDto(Input.DefaultPreset!.Value, Input.CampusNetworkRange), cancellationToken);
        if (!saved.Succeeded)
        {
            ModelState.AddModelError(string.Empty, saved.Error!);
            return Page();
        }

        TempData["StatusMessage"] = $"Settings saved. Sessions without their own integrity settings now use {Input.DefaultPreset}.";
        return RedirectToPage();
    }

    public sealed class InputModel
    {
        [Required(ErrorMessage = "Choose the default integrity level.")]
        public IntegrityPresetLevel? DefaultPreset { get; set; }

        [StringLength(ExamIntegrityPolicy.MaxAllowedIpRangeLength, ErrorMessage = "Keep the network range short, for example 10.20.0.0/16.")]
        public string? CampusNetworkRange { get; set; }
    }
}
