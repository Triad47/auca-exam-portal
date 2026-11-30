using AucaExamPortal.Domain.Integrity;

namespace AucaExamPortal.Web.Pages.Shared;

// The level picker shown on Admin Settings and on each session's integrity page. What each level does is read
// from the real presets, so the screen can never promise something the exam room does not do.
public sealed record IntegrityLevelChoice(string InputName, IntegrityPresetLevel? Selected, bool Disabled = false)
{
    public static readonly IReadOnlyList<(IntegrityPresetLevel Level, string Name, string Use)> Levels =
    [
        (IntegrityPresetLevel.Low, "Low", "Practice tests and open book quizzes."),
        (IntegrityPresetLevel.Medium, "Medium", "Most continuous assessment."),
        (IntegrityPresetLevel.High, "High", "Final exams in a supervised computer lab."),
    ];

    public static IReadOnlyList<(string Text, bool On)> Features(IntegrityPresetLevel level)
    {
        var plain = Create(level, null);
        var withNetwork = Create(level, "10.0.0.0/8");
        return
        [
            ("Questions and options in a different order for each student", plain.RandomizeQuestions),
            ("Student number shown faintly behind the questions", plain.ShowWatermark),
            ("Copy, paste and right click blocked and recorded", plain.BlockCopyPaste),
            ("Opening developer tools (Inspect element) blocked and recorded", plain.BlockCopyPaste),
            (plain.TrackTabSwitches ? $"Leaving the exam page recorded, flagged after {plain.MaxTabSwitchesAllowed} times" : "Leaving the exam page recorded", plain.TrackTabSwitches),
            ("Full screen required, leaving it recorded", plain.EnforceFullscreen),
            ("Connections from outside the campus network recorded", withNetwork.RequireIpMatch),
        ];
    }

    private static ExamIntegrityPolicy Create(IntegrityPresetLevel level, string? network) => level switch
    {
        IntegrityPresetLevel.High => ExamIntegrityPolicy.CreateHigh(1, network),
        IntegrityPresetLevel.Medium => ExamIntegrityPolicy.CreateMedium(1, network),
        _ => ExamIntegrityPolicy.CreateLow(1),
    };
}
