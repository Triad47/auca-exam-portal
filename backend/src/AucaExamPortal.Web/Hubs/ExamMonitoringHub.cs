using AucaExamPortal.Application.Attempts;
using AucaExamPortal.Application.Integrity;
using AucaExamPortal.Domain.Attempts;
using AucaExamPortal.Domain.Integrity;
using AucaExamPortal.Domain.Users;
using AucaExamPortal.Web.Pages.Shared;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace AucaExamPortal.Web.Hubs;

[Authorize]
public sealed class ExamMonitoringHub(
    ExamMonitoringService monitoringService,
    AttemptService attemptService,
    TimeProvider clock) : Hub
{
    [Authorize(Roles = Roles.Invigilator)]
    public async Task JoinSession(int examSessionId)
    {
        var overview = await monitoringService.GetMonitoringOverviewAsync(examSessionId, Context.ConnectionAborted);
        if (!overview.Succeeded)
        {
            throw new HubException(overview.Error);
        }

        await Groups.AddToGroupAsync(Context.ConnectionId, SessionGroup(examSessionId));
        await Clients.Caller.SendAsync("SessionOverview", overview.Value);
    }

    [Authorize(Roles = Roles.Student)]
    public async Task JoinAttempt(int attemptId, string viewId)
    {
        var token = AttemptSessionCookie.ReadForView(Context.GetHttpContext()?.Request, attemptId, viewId);
        var access = await attemptService.GetAttemptForStudentAsync(attemptId, token, Context.ConnectionAborted);
        if (!access.Succeeded
            || access.Value.Status != AttemptStatus.InProgress
            || !access.Value.IsActiveSession)
        {
            throw new HubException("This exam session is no longer active on this device.");
        }

        await Groups.AddToGroupAsync(Context.ConnectionId, StudentGroup(attemptId));
        await Groups.AddToGroupAsync(Context.ConnectionId, SessionStudentsGroup(access.Value.ExamSessionId));
        await Clients.Group(SessionGroup(access.Value.ExamSessionId)).SendAsync("StudentStatusChanged", new
        {
            attemptId,
            studentId = access.Value.StudentId,
            status = access.Value.Status.ToString(),
            endsAt = access.Value.EndsAt,
        });
    }

    [Authorize(Roles = Roles.Invigilator)]
    public async Task WarnStudent(int examSessionId, int attemptId, string message)
    {
        var result = await monitoringService.WarnStudentAsync(
            new WarnStudentRequest(examSessionId, attemptId, message),
            Context.ConnectionAborted);

        if (!result.Succeeded)
        {
            throw new HubException(result.Error);
        }

        await Clients.Group(StudentGroup(attemptId)).SendAsync("InvigilatorWarning", new
        {
            message = message.Trim(),
        });

        await Clients.Group(SessionGroup(examSessionId)).SendAsync("IntegrityFlag", new
        {
            attemptId,
            timestamp = clock.GetUtcNow(),
            eventType = IntegrityNames.Event(IntegrityEventType.InvigilatorWarning),
            details = message.Trim(),
        });
    }

    [Authorize(Roles = Roles.Invigilator)]
    public async Task ExtendStudentTime(int examSessionId, int attemptId, int extraMinutes, string reason)
    {
        var result = await monitoringService.ExtendStudentTimeAsync(
            new ExtendStudentTimeRequest(examSessionId, attemptId, extraMinutes, reason),
            Context.ConnectionAborted);

        if (!result.Succeeded)
        {
            throw new HubException(result.Error);
        }

        await Clients.Group(StudentGroup(attemptId)).SendAsync("TimeExtended", new
        {
            newRemainingSeconds = result.Value.RemainingSeconds,
        });

        await Clients.Group(SessionGroup(examSessionId)).SendAsync("StudentTimeExtended", new
        {
            attemptId,
            totalExtraMinutes = result.Value.TotalExtraMinutes,
            newEndsAt = result.Value.NewEndsAt,
        });
    }

    [Authorize(Roles = Roles.Invigilator)]
    public async Task ForceSubmitStudent(int examSessionId, int attemptId, string reason)
    {
        var result = await monitoringService.ForceSubmitStudentAsync(
            new ForceSubmitRequest(examSessionId, attemptId, reason),
            Context.ConnectionAborted);

        if (!result.Succeeded)
        {
            throw new HubException(result.Error);
        }

        await Clients.Group(StudentGroup(attemptId)).SendAsync("ForceSubmitted", new
        {
            reference = result.Value.SubmissionReference,
        });

        await Clients.Group(SessionGroup(examSessionId)).SendAsync("StudentForceSubmitted", new
        {
            attemptId,
            reference = result.Value.SubmissionReference,
            submittedAt = result.Value.SubmittedAt,
        });
    }

    [Authorize(Roles = Roles.Invigilator)]
    public async Task SendAnnouncement(int examSessionId, string message)
    {
        var result = await monitoringService.BroadcastAnnouncementAsync(
            new BroadcastAnnouncementRequest(examSessionId, message),
            Context.ConnectionAborted);

        if (!result.Succeeded)
        {
            throw new HubException(result.Error);
        }

        await Clients.Group(SessionStudentsGroup(examSessionId)).SendAsync("Announcement", new { message });
        await Clients.Group(SessionGroup(examSessionId)).SendAsync("AnnouncementSent", new { message });
    }

    public static string SessionGroup(int examSessionId) => $"session-{examSessionId}-invigilators";

    public static string SessionStudentsGroup(int examSessionId) => $"session-{examSessionId}-students";

    public static string StudentGroup(int attemptId) => $"attempt-{attemptId}-student";
}
