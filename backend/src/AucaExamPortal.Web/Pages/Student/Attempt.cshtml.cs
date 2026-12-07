using AucaExamPortal.Application.Attempts;
using AucaExamPortal.Application.Exams;
using AucaExamPortal.Application.Integrity;
using AucaExamPortal.Application.Users;
using AucaExamPortal.Domain.Attempts;
using AucaExamPortal.Domain.Integrity;
using AucaExamPortal.Web.Hubs;
using AucaExamPortal.Web.Pages.Shared;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.SignalR;

namespace AucaExamPortal.Web.Pages.Student;

public sealed class AttemptModel(
    AttemptService attemptService,
    IntegrityService integrityService,
    IUserDirectory userDirectory,
    TimeProvider clock,
    IHubContext<ExamMonitoringHub> hubContext) : PageModel
{
    public AttemptAccessDto? Attempt { get; private set; }

    public ExamPaperDto? Paper { get; private set; }

    public IntegrityPolicyDto? Policy { get; private set; }

    public string? StudentNumber { get; private set; }

    public string ViewId { get; private set; } = string.Empty;

    public long RemainingSeconds { get; private set; }

    public IReadOnlyDictionary<Guid, SavedAnswerDto> SavedAnswers { get; private set; } = new Dictionary<Guid, SavedAnswerDto>();

    public string? ErrorMessage { get; private set; }

    public async Task<IActionResult> OnGetAsync(int id, CancellationToken cancellationToken)
    {
        var token = AttemptSessionCookie.Read(Request, id);

        var accessResult = await attemptService.GetAttemptForStudentAsync(id, token, cancellationToken);
        if (!accessResult.Succeeded)
        {
            ErrorMessage = accessResult.Error;
            return Page();
        }

        Attempt = accessResult.Value;

        Policy = await integrityService.GetPolicyForSessionAsync(Attempt.ExamSessionId, cancellationToken);

        var users = await userDirectory.GetByIdsAsync([Attempt.StudentId], cancellationToken);
        if (users.TryGetValue(Attempt.StudentId, out var user))
        {
            StudentNumber = user.StudentNumber;
        }

        // When submitted, display the official submission receipt.
        if (Attempt.Status == AttemptStatus.Submitted)
        {
            return Page();
        }

        // When the session token does not match, the attempt was superseded on another device.
        if (!Attempt.IsActiveSession)
        {
            ErrorMessage = "This session was ended because the exam was opened on another device.";
            return Page();
        }

        // Each student's paper is already shuffled once by the Exams feature, and keeps that order on every reload.
        if (Attempt.Paper is null)
        {
            ErrorMessage = "The exam paper for this session could not be found. Contact the invigilator.";
            return Page();
        }

        Paper = Attempt.Paper;
        ViewId = AttemptSessionCookie.ViewId(token);
        var now = clock.GetUtcNow();
        RemainingSeconds = Math.Max(0, (long)(Attempt.EndsAt - now).TotalSeconds);
        SavedAnswers = Attempt.Answers.ToDictionary(a => a.QuestionId);

        if (await integrityService.CheckNetworkAsync(Attempt.AttemptId, token, HttpContext.Connection.RemoteIpAddress, cancellationToken))
        {
            await NotifyMonitorAsync(Attempt.ExamSessionId, Attempt.AttemptId, IntegrityEventType.IpMismatch,
                "Connected from outside the allowed network.", cancellationToken);
        }

        return Page();
    }

    public async Task<IActionResult> OnPostSaveAnswerAsync(
        [FromBody] SaveAnswerInput? input, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid || input?.OptionIds is null)
        {
            return BadRequest(new { success = false, error = "The answer could not be read. Reload the exam page and try again." });
        }

        var saveResult = await attemptService.SaveAnswerAsync(
            new SaveAnswerRequest(input.AttemptId, AttemptSessionCookie.ReadForView(Request, input.AttemptId, input.ViewId),
                input.QuestionId, input.OptionIds, input.AnswerText),
            cancellationToken);

        if (!saveResult.Succeeded)
        {
            return BadRequest(new { success = false, error = saveResult.Error });
        }

        return new JsonResult(new
        {
            success = true,
            savedAt = Application.KigaliTime.FormatTime(saveResult.Value.SavedAt),
        });
    }

    public async Task<IActionResult> OnPostSubmitAsync(
        [FromBody] SubmitInput? input, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid || input is null)
        {
            return BadRequest(new { success = false, error = "The submission request could not be read. Reload the exam page and try again." });
        }

        var submitResult = await attemptService.SubmitAttemptAsync(
            new SubmitAttemptRequest(input.AttemptId, AttemptSessionCookie.ReadForView(Request, input.AttemptId, input.ViewId)),
            cancellationToken);

        if (!submitResult.Succeeded)
        {
            return BadRequest(new { success = false, error = submitResult.Error });
        }

        await hubContext.Clients
            .Group(ExamMonitoringHub.SessionGroup(submitResult.Value.ExamSessionId))
            .SendAsync("StudentSubmitted", new
            {
                attemptId = submitResult.Value.AttemptId,
                reference = submitResult.Value.SubmissionReference,
                submittedAt = submitResult.Value.SubmittedAt,
            }, cancellationToken);

        return new JsonResult(new
        {
            success = true,
            reference = submitResult.Value.SubmissionReference,
            submittedAt = Application.KigaliTime.Format(submitResult.Value.SubmittedAt),
        });
    }

    public async Task<IActionResult> OnPostRecordIntegrityEventAsync(
        [FromBody] RecordIntegrityEventInput? input, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid || input is null)
        {
            return BadRequest(new { success = false, error = "The exam event could not be read. Reload the exam page to resume reporting." });
        }

        var result = await integrityService.RecordEventAsync(
            new RecordIntegrityEventRequest(
                input.ExamSessionId,
                input.AttemptId,
                AttemptSessionCookie.ReadForView(Request, input.AttemptId, input.ViewId),
                input.EventType,
                input.Details),
            cancellationToken);

        if (!result.Succeeded)
        {
            return BadRequest(new { success = false, error = result.Error });
        }

        await NotifyMonitorAsync(input.ExamSessionId, input.AttemptId, input.EventType, input.Details.Trim(), cancellationToken, result.Value);
        return new JsonResult(new { success = true });
    }

    private Task NotifyMonitorAsync(
        int examSessionId, int attemptId, IntegrityEventType eventType, string details, CancellationToken cancellationToken, long? eventId = null) =>
        hubContext.Clients.Group(ExamMonitoringHub.SessionGroup(examSessionId)).SendAsync("IntegrityFlag", new
        {
            eventId,
            attemptId,
            timestamp = clock.GetUtcNow(),
            eventType = IntegrityNames.Event(eventType),
            details,
        }, cancellationToken);

    public sealed class SaveAnswerInput
    {
        public int AttemptId { get; set; }

        public string ViewId { get; set; } = string.Empty;

        public Guid QuestionId { get; set; }

        public List<Guid> OptionIds { get; set; } = [];

        public string? AnswerText { get; set; }
    }

    public sealed class SubmitInput
    {
        public int AttemptId { get; set; }

        public string ViewId { get; set; } = string.Empty;
    }

    public sealed class RecordIntegrityEventInput
    {
        public int ExamSessionId { get; set; }

        public int AttemptId { get; set; }

        public string ViewId { get; set; } = string.Empty;

        public IntegrityEventType EventType { get; set; }

        public string Details { get; set; } = string.Empty;
    }
}
