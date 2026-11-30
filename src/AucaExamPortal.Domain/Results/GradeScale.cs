namespace AucaExamPortal.Domain.Results;

// AUCA Academic Regulations (September 2023), section D, and the AUCA Examination Policy.
// The regulations define A, B and C and a pass mark of 10/20 (50%). They give no letter below C,
// so marks from 50% to 59.9% show as Pass and marks below 50% as Fail.
public static class GradeScale
{
    public static readonly IReadOnlyList<(decimal MinimumPercentage, string Grade)> Bands =
    [
        (80m, "A"),
        (70m, "B"),
        (60m, "C"),
        (50m, "Pass"),
        (0m, "Fail"),
    ];

    public static IReadOnlyList<string> Grades { get; } = Bands.Select(b => b.Grade).ToList();

    public static string GradeFor(decimal percentage) =>
        Bands.First(band => percentage >= band.MinimumPercentage).Grade;
}
