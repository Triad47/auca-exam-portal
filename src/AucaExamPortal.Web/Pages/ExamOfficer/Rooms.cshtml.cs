using System.ComponentModel.DataAnnotations;
using AucaExamPortal.Application.Scheduling;
using AucaExamPortal.Domain.Scheduling;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace AucaExamPortal.Web.Pages.ExamOfficer;

public sealed class RoomsModel(ScheduleService scheduleService) : PageModel
{
    public IReadOnlyList<RoomDto> Rooms { get; private set; } = [];

    [BindProperty]
    [Required(ErrorMessage = "Enter the room name.")]
    [StringLength(Room.MaxNameLength, ErrorMessage = "Keep the room name to 100 characters or fewer.")]
    public string Name { get; set; } = string.Empty;

    [BindProperty]
    [Required(ErrorMessage = "Enter the number of exam seats.")]
    [Range(1, 2000, ErrorMessage = "Seats must be a whole number from 1 to 2000.")]
    public int? Capacity { get; set; }

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        Rooms = await scheduleService.ListRoomsAsync(cancellationToken);
    }

    public async Task<IActionResult> OnPostAsync(CancellationToken cancellationToken)
    {
        if (ModelState.IsValid)
        {
            var created = await scheduleService.CreateRoomAsync(Name, Capacity!.Value, cancellationToken);
            if (created.Succeeded)
            {
                TempData["StatusMessage"] = $"{Name.Trim()} added.";
                return RedirectToPage();
            }

            ModelState.AddModelError(string.Empty, created.Error!);
        }

        Rooms = await scheduleService.ListRoomsAsync(cancellationToken);
        return Page();
    }
}
