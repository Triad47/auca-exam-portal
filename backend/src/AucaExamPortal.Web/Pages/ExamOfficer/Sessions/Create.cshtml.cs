using System.ComponentModel.DataAnnotations;
using AucaExamPortal.Application;
using AucaExamPortal.Application.Academic;
using AucaExamPortal.Application.Scheduling;
using AucaExamPortal.Application.Users;
using AucaExamPortal.Domain.Scheduling;
using AucaExamPortal.Domain.Users;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace AucaExamPortal.Web.Pages.ExamOfficer.Sessions;

public sealed class CreateModel(ScheduleService scheduleService, CourseService courseService, UserService userService) : PageModel
{
    [BindProperty]
    public InputModel Input { get; set; } = new();

    public IReadOnlyList<SelectListItem> CourseOptions { get; private set; } = [];

    public IReadOnlyList<SelectListItem> RoomOptions { get; private set; } = [];

    public IReadOnlyList<UserSummaryDto> InvigilatorOptions { get; private set; } = [];

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        await LoadOptionsAsync(cancellationToken);
    }

    public async Task<IActionResult> OnPostAsync(CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            await LoadOptionsAsync(cancellationToken);
            return Page();
        }

        var created = await scheduleService.CreateSessionAsync(
            new CreateSessionRequest(
                Input.CourseId!.Value,
                Input.Title,
                KigaliTime.FromLocal(Input.StartsAt!.Value),
                Input.DurationMinutes!.Value,
                Input.RoomId!.Value,
                Input.InvigilatorIds),
            cancellationToken);

        if (!created.Succeeded)
        {
            ModelState.AddModelError(string.Empty, created.Error!);
            await LoadOptionsAsync(cancellationToken);
            return Page();
        }

        TempData["StatusMessage"] = $"{Input.Title.Trim()} scheduled. Enrolled students will be emailed.";
        return RedirectToPage("Details", new { id = created.Value });
    }

    private async Task LoadOptionsAsync(CancellationToken cancellationToken)
    {
        CourseOptions = (await courseService.ListAllForSelectionAsync(cancellationToken))
            .Select(c => new SelectListItem($"{c.Code} {c.Title}", c.Id.ToString()))
            .ToList();
        RoomOptions = (await scheduleService.ListRoomsAsync(cancellationToken))
            .Select(r => new SelectListItem($"{r.Name} ({r.Capacity} seats)", r.Id.ToString()))
            .ToList();
        InvigilatorOptions = await userService.ListInRoleAsync(Roles.Invigilator, cancellationToken);
    }

    public sealed class InputModel
    {
        [Required(ErrorMessage = "Choose the course this exam is for.")]
        public int? CourseId { get; set; }

        [Required(ErrorMessage = "Enter a name for the exam.")]
        [StringLength(ExamSession.MaxTitleLength, ErrorMessage = "Keep the name to 150 characters or fewer.")]
        public string Title { get; set; } = "Final exam";

        [Required(ErrorMessage = "Choose the date and start time.")]
        public DateTime? StartsAt { get; set; }

        [Required(ErrorMessage = "Enter the duration in minutes.")]
        [Range(15, ScheduleService.MaxDurationMinutes, ErrorMessage = "The duration must be from 15 to 360 minutes.")]
        public int? DurationMinutes { get; set; }

        [Required(ErrorMessage = "Choose a room.")]
        public int? RoomId { get; set; }

        public List<string> InvigilatorIds { get; set; } = [];
    }
}
