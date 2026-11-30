namespace AucaExamPortal.Domain.Integrity;

// Portal wide integrity settings chosen by the administrator. There is only ever one row.
// They apply to every session the exam office has not configured itself.
public sealed class IntegrityDefaults
{
    public const int SingletonId = 1;

    private IntegrityDefaults() { }

    public IntegrityDefaults(IntegrityPresetLevel defaultPreset, string? campusNetworkRange)
    {
        Id = SingletonId;
        Update(defaultPreset, campusNetworkRange);
    }

    public int Id { get; private set; }

    public IntegrityPresetLevel DefaultPreset { get; private set; }

    // Applied only when the default preset can check the network (Medium or High).
    public string? CampusNetworkRange { get; private set; }

    public void Update(IntegrityPresetLevel defaultPreset, string? campusNetworkRange)
    {
        if (defaultPreset is not (IntegrityPresetLevel.Low or IntegrityPresetLevel.Medium or IntegrityPresetLevel.High))
        {
            throw new ArgumentException("The default must be Low, Medium or High.", nameof(defaultPreset));
        }

        DefaultPreset = defaultPreset;
        CampusNetworkRange = string.IsNullOrWhiteSpace(campusNetworkRange) ? null : campusNetworkRange.Trim();
    }

    public ExamIntegrityPolicy CreatePolicyFor(int examSessionId) => DefaultPreset switch
    {
        IntegrityPresetLevel.Medium => ExamIntegrityPolicy.CreateMedium(examSessionId, CampusNetworkRange),
        IntegrityPresetLevel.High => ExamIntegrityPolicy.CreateHigh(examSessionId, CampusNetworkRange),
        _ => ExamIntegrityPolicy.CreateLow(examSessionId),
    };
}
