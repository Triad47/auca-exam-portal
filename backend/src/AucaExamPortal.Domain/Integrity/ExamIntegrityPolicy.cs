namespace AucaExamPortal.Domain.Integrity;

// Controls exam security restrictions for an exam session.
// Policies lock once the session starts so students sit under consistent rules.
public sealed class ExamIntegrityPolicy
{
    public const int MaxAllowedIpRangeLength = 100;

    private ExamIntegrityPolicy()
    {
    }

    public ExamIntegrityPolicy(
        int examSessionId,
        IntegrityPresetLevel presetLevel,
        bool randomizeQuestions,
        bool blockCopyPaste,
        bool trackTabSwitches,
        int? maxTabSwitchesAllowed,
        bool enforceFullscreen,
        bool showWatermark,
        bool requireIpMatch,
        string? allowedIpRange = null)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(examSessionId);
        if (maxTabSwitchesAllowed.HasValue)
        {
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maxTabSwitchesAllowed.Value);
        }

        ExamSessionId = examSessionId;
        PresetLevel = presetLevel;
        RandomizeQuestions = randomizeQuestions;
        BlockCopyPaste = blockCopyPaste;
        TrackTabSwitches = trackTabSwitches;
        MaxTabSwitchesAllowed = maxTabSwitchesAllowed;
        EnforceFullscreen = enforceFullscreen;
        ShowWatermark = showWatermark;
        RequireIpMatch = requireIpMatch;
        AllowedIpRange = allowedIpRange?.Trim();
    }

    public int Id { get; private set; }

    public int ExamSessionId { get; private set; }

    public IntegrityPresetLevel PresetLevel { get; private set; }

    public bool RandomizeQuestions { get; private set; }

    public bool BlockCopyPaste { get; private set; }

    public bool TrackTabSwitches { get; private set; }

    public int? MaxTabSwitchesAllowed { get; private set; }

    public bool EnforceFullscreen { get; private set; }

    public bool ShowWatermark { get; private set; }

    public bool RequireIpMatch { get; private set; }

    public string? AllowedIpRange { get; private set; }

    public static ExamIntegrityPolicy CreateLow(int examSessionId) =>
        new(
            examSessionId,
            IntegrityPresetLevel.Low,
            randomizeQuestions: false,
            blockCopyPaste: false,
            trackTabSwitches: false,
            maxTabSwitchesAllowed: null,
            enforceFullscreen: false,
            showWatermark: true,
            requireIpMatch: false,
            allowedIpRange: null);

    public static ExamIntegrityPolicy CreateMedium(int examSessionId, string? allowedIpRange = null) =>
        new(
            examSessionId,
            IntegrityPresetLevel.Medium,
            randomizeQuestions: true,
            blockCopyPaste: true,
            trackTabSwitches: true,
            maxTabSwitchesAllowed: 5,
            enforceFullscreen: false,
            showWatermark: true,
            requireIpMatch: !string.IsNullOrWhiteSpace(allowedIpRange),
            allowedIpRange: allowedIpRange);

    public static ExamIntegrityPolicy CreateHigh(int examSessionId, string? allowedIpRange = null) =>
        new(
            examSessionId,
            IntegrityPresetLevel.High,
            randomizeQuestions: true,
            blockCopyPaste: true,
            trackTabSwitches: true,
            maxTabSwitchesAllowed: 3,
            enforceFullscreen: true,
            showWatermark: true,
            requireIpMatch: !string.IsNullOrWhiteSpace(allowedIpRange),
            allowedIpRange: allowedIpRange);

    public void ApplyPreset(IntegrityPresetLevel preset, DateTimeOffset sessionStartsAt, DateTimeOffset now, string? allowedIpRange = null)
    {
        EnsureNotLocked(sessionStartsAt, now);

        switch (preset)
        {
            case IntegrityPresetLevel.Low:
                PresetLevel = IntegrityPresetLevel.Low;
                RandomizeQuestions = false;
                BlockCopyPaste = false;
                TrackTabSwitches = false;
                MaxTabSwitchesAllowed = null;
                EnforceFullscreen = false;
                ShowWatermark = true;
                RequireIpMatch = false;
                AllowedIpRange = null;
                break;

            case IntegrityPresetLevel.Medium:
                PresetLevel = IntegrityPresetLevel.Medium;
                RandomizeQuestions = true;
                BlockCopyPaste = true;
                TrackTabSwitches = true;
                MaxTabSwitchesAllowed = 5;
                EnforceFullscreen = false;
                ShowWatermark = true;
                RequireIpMatch = !string.IsNullOrWhiteSpace(allowedIpRange);
                AllowedIpRange = allowedIpRange?.Trim();
                break;

            case IntegrityPresetLevel.High:
                PresetLevel = IntegrityPresetLevel.High;
                RandomizeQuestions = true;
                BlockCopyPaste = true;
                TrackTabSwitches = true;
                MaxTabSwitchesAllowed = 3;
                EnforceFullscreen = true;
                ShowWatermark = true;
                RequireIpMatch = !string.IsNullOrWhiteSpace(allowedIpRange);
                AllowedIpRange = allowedIpRange?.Trim();
                break;

            default:
                throw new ArgumentException("Use UpdateCustom to configure custom policies.", nameof(preset));
        }
    }

    public void UpdateCustom(
        DateTimeOffset sessionStartsAt,
        DateTimeOffset now,
        bool randomizeQuestions,
        bool blockCopyPaste,
        bool trackTabSwitches,
        int? maxTabSwitchesAllowed,
        bool enforceFullscreen,
        bool showWatermark,
        bool requireIpMatch,
        string? allowedIpRange)
    {
        EnsureNotLocked(sessionStartsAt, now);

        if (maxTabSwitchesAllowed.HasValue)
        {
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maxTabSwitchesAllowed.Value);
        }

        PresetLevel = IntegrityPresetLevel.Custom;
        RandomizeQuestions = randomizeQuestions;
        BlockCopyPaste = blockCopyPaste;
        TrackTabSwitches = trackTabSwitches;
        MaxTabSwitchesAllowed = maxTabSwitchesAllowed;
        EnforceFullscreen = enforceFullscreen;
        ShowWatermark = showWatermark;
        RequireIpMatch = requireIpMatch;
        AllowedIpRange = allowedIpRange?.Trim();
    }

    public bool IsLocked(DateTimeOffset sessionStartsAt, DateTimeOffset now) =>
        now >= sessionStartsAt;

    private void EnsureNotLocked(DateTimeOffset sessionStartsAt, DateTimeOffset now)
    {
        if (IsLocked(sessionStartsAt, now))
        {
            throw new InvalidOperationException("Integrity policy cannot be modified after the exam session has started.");
        }
    }
}
