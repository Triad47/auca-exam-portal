namespace AucaExamPortal.Application;

public static class Wording
{
    public static string Count(int count, string singular, string plural) => $"{count} {(count == 1 ? singular : plural)}";
}
