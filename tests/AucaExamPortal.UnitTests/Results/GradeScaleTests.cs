using AucaExamPortal.Domain.Results;

namespace AucaExamPortal.UnitTests.Results;

public sealed class GradeScaleTests
{
    [Theory]
    [InlineData(100, "A")]
    [InlineData(80, "A")]
    [InlineData(79.9, "B")]
    [InlineData(70, "B")]
    [InlineData(69.9, "C")]
    [InlineData(60, "C")]
    [InlineData(59.9, "Pass")]
    [InlineData(50, "Pass")]
    [InlineData(49.9, "Fail")]
    [InlineData(0, "Fail")]
    public void GradeFor_AucaBoundaries_GivesTheRegulationGrade(decimal percentage, string expected)
    {
        Assert.Equal(expected, GradeScale.GradeFor(percentage));
    }
}
