using AucaExamPortal.Application.Results;

namespace AucaExamPortal.UnitTests.Results;

public sealed class TranscriptSummaryTests
{
    [Fact]
    public void Summary_DifferentCredits_WeightsTheAverageAndUsesExistingGradeBands()
    {
        var when = new DateTimeOffset(2026, 12, 1, 7, 0, 0, TimeSpan.Zero);
        var transcript = new TranscriptDocumentDto(1, "Student", "25123", "ABCD2345EFGH", when,
        [
            new("TEST 100", "First course", 4, "Final", when, 80, "A"),
            new("TEST 200", "Second course", 2, "Final", when, 60, "C"),
        ]);
        Assert.Equal(6, transcript.TotalCredits);
        Assert.Equal(73.3m, transcript.WeightedAverage);
        Assert.Equal("B", transcript.OverallGrade);
        Assert.Contains("Fail below 50%", TranscriptDocumentDto.GradeKey);
    }

    [Fact]
    public void Summary_NoResults_DoesNotDivideByZero()
    {
        var transcript = new TranscriptDocumentDto(1, "Student", null, "ABCD2345EFGH",
            new DateTimeOffset(2026, 12, 1, 7, 0, 0, TimeSpan.Zero), []);
        Assert.Equal(0, transcript.TotalCredits);
        Assert.Equal(0m, transcript.WeightedAverage);
    }
}
