using AucaExamPortal.Domain.Academic;

namespace AucaExamPortal.UnitTests.Academic;

public sealed class CourseTests
{
    [Theory]
    [InlineData("SENG 2111", "SENG 2111")]
    [InlineData("seng 2111", "SENG 2111")]
    [InlineData("  SENG   2111 ", "SENG 2111")]
    public void NormalizeCode_MessyInput_ReturnsCapitalsWithSingleSpaces(string input, string expected)
    {
        Assert.Equal(expected, Course.NormalizeCode(input));
    }

    [Fact]
    public void Constructor_ZeroCredits_IsRejected()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new Course(1, "SENG 2111", "Programming", 0));
    }

    [Fact]
    public void Enroll_SameStudentTwice_KeepsOneEnrollment()
    {
        var course = new Course(1, "SENG 2111", "Programming", 4);
        var enrolledAt = new DateTimeOffset(2026, 11, 18, 8, 0, 0, TimeSpan.Zero);

        course.Enroll("student-1", enrolledAt);
        course.Enroll("student-1", enrolledAt.AddDays(1));

        var enrollment = Assert.Single(course.Enrollments);
        Assert.Equal(enrolledAt, enrollment.EnrolledAt);
    }
}
