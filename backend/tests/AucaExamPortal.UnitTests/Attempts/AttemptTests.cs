using AucaExamPortal.Domain.Attempts;

namespace AucaExamPortal.UnitTests.Attempts;

public sealed class AttemptTests
{
    private static readonly DateTimeOffset StartTime = new(2026, 11, 18, 9, 0, 0, TimeSpan.FromHours(2));
    private static readonly Guid PaperId = Guid.NewGuid();
    private static readonly Guid QuestionId = Guid.NewGuid();
    private static readonly Guid OptionA = Guid.NewGuid();
    private static readonly Guid OptionB = Guid.NewGuid();

    [Fact]
    public void Constructor_ValidArguments_InitializesInProgressAttemptWithUtcTimes()
    {
        var attempt = new Attempt(10, "student-1", PaperId, "token-abc", StartTime, "192.168.1.10");

        Assert.Equal(10, attempt.ExamSessionId);
        Assert.Equal(PaperId, attempt.PaperId);
        Assert.Equal("student-1", attempt.StudentId);
        Assert.Equal("token-abc", attempt.SessionToken);
        Assert.Equal(StartTime.ToUniversalTime(), attempt.StartedAt);
        Assert.Equal(TimeSpan.Zero, attempt.StartedAt.Offset);
        Assert.Equal(AttemptStatus.InProgress, attempt.Status);
        Assert.Equal("192.168.1.10", attempt.IpAddress);
        Assert.Null(attempt.SubmittedAt);
        Assert.Null(attempt.SubmissionReference);
        Assert.Equal(0, attempt.ExtraMinutes);
        Assert.Empty(attempt.Answers);
    }

    [Fact]
    public void ReplaceSessionToken_ValidNewToken_UpdatesSessionTokenAndIp()
    {
        var attempt = new Attempt(10, "student-1", PaperId, "token-initial", StartTime);

        attempt.ReplaceSessionToken("token-device-2", "192.168.1.20");

        Assert.Equal("token-device-2", attempt.SessionToken);
        Assert.Equal("192.168.1.20", attempt.IpAddress);
    }

    [Fact]
    public void EndForNewSession_InProgressAttempt_ChangesStatusToEndedByNewSession()
    {
        var attempt = new Attempt(10, "student-1", PaperId, "token-initial", StartTime);

        attempt.EndForNewSession();

        Assert.Equal(AttemptStatus.EndedByNewSession, attempt.Status);
    }

    [Fact]
    public void RecordAnswer_NewQuestion_AddsAnswer()
    {
        var attempt = new Attempt(10, "student-1", PaperId, "token-initial", StartTime);
        var saveTime = StartTime.AddMinutes(5);

        var answer = attempt.RecordAnswer(QuestionId, [OptionA], null, saveTime);

        Assert.Single(attempt.Answers);
        Assert.Equal(QuestionId, answer.QuestionId);
        Assert.Equal([OptionA], answer.OptionIds);
        Assert.Equal(saveTime.ToUniversalTime(), answer.LastSavedAt);
    }

    [Fact]
    public void RecordAnswer_ExistingQuestion_UpdatesAnswerIdempotently()
    {
        var attempt = new Attempt(10, "student-1", PaperId, "token-initial", StartTime);
        attempt.RecordAnswer(QuestionId, [OptionA], null, StartTime.AddMinutes(5));

        var updated = attempt.RecordAnswer(QuestionId, [OptionB], null, StartTime.AddMinutes(10));
        var unchanged = attempt.RecordAnswer(QuestionId, [OptionB], null, StartTime.AddMinutes(12));

        Assert.Single(attempt.Answers);
        Assert.Equal([OptionB], updated.OptionIds);
        Assert.Equal(StartTime.AddMinutes(10).ToUniversalTime(), unchanged.LastSavedAt);
    }

    [Fact]
    public void Submit_InProgressAttempt_SetsSubmittedStatusAndReference()
    {
        var attempt = new Attempt(10, "student-1", PaperId, "token-initial", StartTime);
        var submitTime = StartTime.AddHours(2);

        attempt.Submit("AUCA-RECEIPT-12345", submitTime);

        Assert.Equal(AttemptStatus.Submitted, attempt.Status);
        Assert.Equal("AUCA-RECEIPT-12345", attempt.SubmissionReference);
        Assert.Equal(submitTime.ToUniversalTime(), attempt.SubmittedAt);
    }

    [Fact]
    public void Submit_AlreadySubmittedAttempt_ThrowsInvalidOperationException()
    {
        var attempt = new Attempt(10, "student-1", PaperId, "token-initial", StartTime);
        attempt.Submit("AUCA-RECEIPT-12345", StartTime.AddHours(2));

        Assert.Throws<InvalidOperationException>(() => attempt.Submit("AUCA-RECEIPT-67890", StartTime.AddHours(2)));
    }

    [Fact]
    public void ExtendDuration_PositiveMinutes_IncreasesExtraMinutes()
    {
        var attempt = new Attempt(10, "student-1", PaperId, "token-initial", StartTime);

        attempt.ExtendDuration(15);
        attempt.ExtendDuration(10);

        Assert.Equal(25, attempt.ExtraMinutes);
    }
}
