using AucaExamPortal.Application.Attempts;
using AucaExamPortal.Application.Exams;
using AucaExamPortal.Domain.Attempts;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace AucaExamPortal.Web.Pages.Student;

public sealed class AttemptModel(
    AttemptService attemptService,
    IExamPaperService paperService,
    TimeProvider clock) : PageModel
{
    public AttemptAccessDto? Attempt { get; private set; }

    public ExamPaperDto? Paper { get; private set; }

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

        Paper = paper;
        var now = clock.GetUtcNow();
        RemainingSeconds = Math.Max(0, (long)(Attempt.EndsAt - now).TotalSeconds);
        SavedAnswers = Attempt.Answers.ToDictionary(a => a.QuestionId, a => a.AnswerText);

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

        return new JsonResult(new
        {
            success = true,
            reference = submitResult.Value.SubmissionReference,
            submittedAt = Application.KigaliTime.Format(submitResult.Value.SubmittedAt),
        });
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
}
