using AucaExamPortal.Domain.Integrity;

namespace AucaExamPortal.Web.Pages.Shared;

public static class IntegrityNames
{
    public static string Event(IntegrityEventType type) => type switch
    {
        IntegrityEventType.TabSwitched => "Left the exam tab",
        IntegrityEventType.FullscreenExited => "Left full screen",
        IntegrityEventType.CopyPasteAttempted => "Tried to copy or paste",
        IntegrityEventType.IpMismatch => "Outside allowed network",
        IntegrityEventType.InvigilatorWarning => "Invigilator warning",
        IntegrityEventType.DeveloperToolsOpened => "Unverified browser signal",
        _ => type.ToString(),
    };

    public static string Incident(IncidentCategory category) => category switch
    {
        IncidentCategory.SuspectedMisconduct => "Suspected misconduct",
        IncidentCategory.TechnicalProblem => "Technical problem",
        IncidentCategory.Health => "Health",
        IncidentCategory.Disruption => "Disruption",
        _ => "Other",
    };

    public static string Outcome(IntegrityOutcome outcome) => outcome switch
    {
        IntegrityOutcome.NoAction => "No action needed",
        IntegrityOutcome.Warning => "Warning given",
        IntegrityOutcome.Referred => "Referred to the disciplinary committee",
        _ => outcome.ToString(),
    };

    public static string OutcomeTone(IntegrityOutcome outcome) => outcome switch
    {
        IntegrityOutcome.NoAction => "status-pill--ok",
        IntegrityOutcome.Warning => "status-pill--warn",
        _ => "status-pill--danger",
    };

    public static string Attendance(AttendanceStatus status) => status switch
    {
        AttendanceStatus.Present => "Present",
        AttendanceStatus.Late => "Late",
        _ => "Absent",
    };

    public static string Level(IntegrityPresetLevel level) => level switch
    {
        IntegrityPresetLevel.Low => "Low: watermark only",
        IntegrityPresetLevel.Medium => "Medium: block copy and paste, record tab switches",
        IntegrityPresetLevel.High => "High: medium rules plus full screen",
        IntegrityPresetLevel.Custom => "Custom",
        _ => level.ToString(),
    };
}
