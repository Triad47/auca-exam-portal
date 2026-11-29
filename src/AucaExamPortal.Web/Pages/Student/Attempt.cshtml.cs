using System.Security.Claims;
using AucaExamPortal.Application.Attempts;
using AucaExamPortal.Application.Exams;
using AucaExamPortal.Application.Integrity;
using AucaExamPortal.Application.Users;
using AucaExamPortal.Domain.Attempts;
using AucaExamPortal.Domain.Integrity;
using AucaExamPortal.Web.Hubs;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.SignalR;

namespace AucaExamPortal.Web.Pages.Student;

public sealed class AttemptModel(
    AttemptService attemptService,
    IExamPaperService paperService,
    IntegrityService integrityService,
    IUserDirectory userDirectory,
    TimeProvider clock,
    IHubContext<ExamMonitoringHub> hubContext) : PageModel
{
    public AttemptAccessDto? Attempt { get; private set; }

    public ExamPaperDto? Paper { get; private set; }

    public IntegrityPolicyDto? Policy { get; private set; }

    public string? StudentNumber { get; private set; }

    public string SessionToken { get; private set; } = string.Empty;

    public long RemainingSeconds { get; private set; }

    public IReadOnlyDictionary<int, string?> SavedAnswers { get; private set; } = new Dictionary<int, string?>();

    public string? ErrorMessage { get; private set; }

    public async Task<IActionResult> OnGetAsync(int id, CancellationToken cancellationToken)
    {
        var cookieKey = $"exam_token_{id}";
        var token = Request.Cookies[cookieKey] ?? Request.Query["token"].ToString();

        var accessResult = await attemptService.GetAttemptForStudentAsync(id, token, cancellationToken);
        if (!accessResult.Succeeded)
        {
            ErrorMessage = accessResult.Error;
            return Page();
        }

        Attempt = accessResult.Value;
        SessionToken = token;

        Policy = await integrityService.GetPolicyForSessionAsync(Attempt.ExamSessionId, cancellationToken);

        var users = await userDirectory.GetByIdsAsync([Attempt.StudentId], cancellationToken);
        if (users.TryGetValue(Attempt.StudentId, out var user))
        {
            StudentNumber = user.StudentNumber;
        }

        // When submitted, display the official submission receipt.
        if (Attempt.Status == AttemptStatus.Submitted)
        {
            Paper = await paperService.GetPaperForSessionAsync(Attempt.ExamSessionId, cancellationToken);
            return Page();
        }

        // When the session token does not match, the attempt was superseded on another device.
        if (!Attempt.IsActiveSession)
        {
            ErrorMessage = "This session was ended because the exam was opened on another device.";
            return Page();
        }

        var paper = await paperService.GetPaperForSessionAsync(Attempt.ExamSessionId, cancellationToken);
        if (paper is null)
        {
            ErrorMessage = "The exam paper for this session could not be found. Contact the invigilator.";
            return Page();
        }

        if (Policy?.RandomizeQuestions == true)
        {
            // Deterministic shuffle based on AttemptId so order is stable across page reloads for the same sitting.
            var rng = new Random(Attempt.AttemptId);
            paper = paper with
            {
                Questions = [.. paper.Questions.OrderBy(_ => rng.Next())]
            };
        }

        Paper = paper;
        var now = clock.GetUtcNow();
        RemainingSeconds = Math.Max(0, (long)(Attempt.EndsAt - now).TotalSeconds);
        SavedAnswers = Attempt.Answers.ToDictionary(a => a.QuestionId, a => a.AnswerText);

        if (Policy?.RequireIpMatch == true && !string.IsNullOrWhiteSpace(Policy.AllowedIpRange))
        {
            var clientIp = HttpContext.Connection.RemoteIpAddress?.ToString();
            if (!string.IsNullOrWhiteSpace(clientIp) && !clientIp.StartsWith(Policy.AllowedIpRange, StringComparison.OrdinalIgnoreCase))
            {
                await integrityService.RecordEventAsync(
                    new RecordIntegrityEventRequest(
                        Attempt.ExamSessionId,
                        Attempt.AttemptId,
                        SessionToken,
                        IntegrityEventType.IpMismatch,
                        $"Connected from {clientIp}, outside allowed range {Policy.AllowedIpRange}"),
                    cancellationToken);
            }
        }

        return Page();
    }

    public async Task<IActionResult> OnPostSaveAnswerAsync(
        [FromBody] SaveAnswerInput input, CancellationToken cancellationToken)
    {
        if (input is null)
        {
            return BadRequest(new { success = false, error = "Invalid answer save request." });
        }

        var saveResult = await attemptService.SaveAnswerAsync(
            new SaveAnswerRequest(input.AttemptId, input.SessionToken, input.QuestionId, input.AnswerText),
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
        [FromBody] SubmitInput input, CancellationToken cancellationToken)
    {
        if (input is null)
        {
            return BadRequest(new { success = false, error = "Invalid submit request." });
        }

        var submitResult = await attemptService.SubmitAttemptAsync(
            new SubmitAttemptRequest(input.AttemptId, input.SessionToken),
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
        [FromBody] RecordIntegrityEventInput input, CancellationToken cancellationToken)
    {
        if (input is null)
        {
            return BadRequest(new { success = false, error = "Invalid event request." });
        }

        var result = await integrityService.RecordEventAsync(
            new RecordIntegrityEventRequest(
                input.ExamSessionId,
                input.AttemptId,
                input.SessionToken,
                input.EventType,
                input.Details),
            cancellationToken);

        if (!result.Succeeded)
        {
            return BadRequest(new { success = false, error = result.Error });
        }

        await hubContext.Clients
            .Group(ExamMonitoringHub.SessionGroup(input.ExamSessionId))
            .SendAsync("IntegrityFlag", new
            {
                attemptId = input.AttemptId,
                studentId = User.FindFirstValue(ClaimTypes.NameIdentifier),
                timestamp = clock.GetUtcNow(),
                eventType = input.EventType.ToString(),
                details = input.Details,
            }, cancellationToken);

        return new JsonResult(new { success = true });
    }

    public sealed class SaveAnswerInput
    {
        public int AttemptId { get; set; }

        public string SessionToken { get; set; } = string.Empty;

        public int QuestionId { get; set; }

        public string? AnswerText { get; set; }
    }

    public sealed class SubmitInput
    {
        public int AttemptId { get; set; }

        public string SessionToken { get; set; } = string.Empty;
    }

    public sealed class RecordIntegrityEventInput
    {
        public int ExamSessionId { get; set; }

        public int AttemptId { get; set; }

        public string SessionToken { get; set; } = string.Empty;

        public IntegrityEventType EventType { get; set; }

        public string Details { get; set; } = string.Empty;
    }
}
