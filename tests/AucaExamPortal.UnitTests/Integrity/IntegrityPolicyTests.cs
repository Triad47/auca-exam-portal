using AucaExamPortal.Domain.Integrity;

namespace AucaExamPortal.UnitTests.Integrity;

public sealed class IntegrityPolicyTests
{
    private static readonly DateTimeOffset NineAm = new(2026, 11, 25, 9, 0, 0, TimeSpan.Zero);

    [Fact]
    public void CreateLow_ReturnsExpectedDefaults()
    {
        var policy = ExamIntegrityPolicy.CreateLow(10);

        Assert.Equal(10, policy.ExamSessionId);
        Assert.Equal(IntegrityPresetLevel.Low, policy.PresetLevel);
        Assert.False(policy.RandomizeQuestions);
        Assert.False(policy.BlockCopyPaste);
        Assert.False(policy.TrackTabSwitches);
        Assert.Null(policy.MaxTabSwitchesAllowed);
        Assert.False(policy.EnforceFullscreen);
        Assert.True(policy.ShowWatermark);
        Assert.False(policy.RequireIpMatch);
        Assert.Null(policy.AllowedIpRange);
    }

    [Fact]
    public void CreateMedium_ReturnsExpectedDefaults()
    {
        var policy = ExamIntegrityPolicy.CreateMedium(10);

        Assert.Equal(10, policy.ExamSessionId);
        Assert.Equal(IntegrityPresetLevel.Medium, policy.PresetLevel);
        Assert.True(policy.RandomizeQuestions);
        Assert.True(policy.BlockCopyPaste);
        Assert.True(policy.TrackTabSwitches);
        Assert.Equal(5, policy.MaxTabSwitchesAllowed);
        Assert.False(policy.EnforceFullscreen);
        Assert.True(policy.ShowWatermark);
        Assert.False(policy.RequireIpMatch);
    }

    [Fact]
    public void CreateHigh_ReturnsExpectedDefaults()
    {
        var policy = ExamIntegrityPolicy.CreateHigh(10, "192.168.1.0/24");

        Assert.Equal(10, policy.ExamSessionId);
        Assert.Equal(IntegrityPresetLevel.High, policy.PresetLevel);
        Assert.True(policy.RandomizeQuestions);
        Assert.True(policy.BlockCopyPaste);
        Assert.True(policy.TrackTabSwitches);
        Assert.Equal(3, policy.MaxTabSwitchesAllowed);
        Assert.True(policy.EnforceFullscreen);
        Assert.True(policy.ShowWatermark);
        Assert.True(policy.RequireIpMatch);
        Assert.Equal("192.168.1.0/24", policy.AllowedIpRange);
    }

    [Fact]
    public void ApplyPreset_BeforeSessionStarts_UpdatesPolicy()
    {
        var policy = ExamIntegrityPolicy.CreateLow(10);
        var beforeStart = NineAm.AddMinutes(-15);

        policy.ApplyPreset(IntegrityPresetLevel.High, NineAm, beforeStart, "10.0.0.0/16");

        Assert.Equal(IntegrityPresetLevel.High, policy.PresetLevel);
        Assert.True(policy.EnforceFullscreen);
        Assert.True(policy.RequireIpMatch);
        Assert.Equal("10.0.0.0/16", policy.AllowedIpRange);
    }

    [Fact]
    public void ApplyPreset_AfterSessionStarts_ThrowsInvalidOperationException()
    {
        var policy = ExamIntegrityPolicy.CreateLow(10);
        var afterStart = NineAm.AddMinutes(5);

        var ex = Assert.Throws<InvalidOperationException>(() =>
            policy.ApplyPreset(IntegrityPresetLevel.High, NineAm, afterStart));

        Assert.Contains("cannot be modified after the exam session has started", ex.Message);
    }

    [Fact]
    public void UpdateCustom_AfterSessionStarts_ThrowsInvalidOperationException()
    {
        var policy = ExamIntegrityPolicy.CreateLow(10);
        var afterStart = NineAm.AddMinutes(1);

        var ex = Assert.Throws<InvalidOperationException>(() =>
            policy.UpdateCustom(NineAm, afterStart, true, true, true, 2, true, true, false, null));

        Assert.Contains("cannot be modified after the exam session has started", ex.Message);
    }

    [Fact]
    public void IntegrityEvent_CreationAndMarkReviewed_UpdatesReviewMetadataWithoutPenalizingStudent()
    {
        var timestamp = NineAm.AddMinutes(20);
        var evt = new IntegrityEvent(10, "student-1", 42, IntegrityEventType.TabSwitched, timestamp, "Switched away for 3s");

        Assert.Equal(10, evt.ExamSessionId);
        Assert.Equal("student-1", evt.StudentId);
        Assert.Equal(42, evt.AttemptId);
        Assert.Equal(IntegrityEventType.TabSwitched, evt.EventType);
        Assert.Equal(timestamp, evt.Timestamp);
        Assert.Equal("Switched away for 3s", evt.Details);
        Assert.False(evt.Reviewed);
        Assert.Null(evt.ReviewedById);
        Assert.Null(evt.ReviewedAt);

        var reviewTime = NineAm.AddMinutes(25);
        evt.MarkReviewed("invigilator-1", reviewTime, "Accidental swipe gesture verified");

        Assert.True(evt.Reviewed);
        Assert.Equal("invigilator-1", evt.ReviewedById);
        Assert.Equal(reviewTime, evt.ReviewedAt);
        Assert.Equal("Accidental swipe gesture verified", evt.ReviewNotes);
    }
}
