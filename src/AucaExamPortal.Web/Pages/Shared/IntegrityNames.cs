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
        IntegrityEventType.DeveloperToolsOpened => "Opened developer tools",
        _ => type.ToString(),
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
