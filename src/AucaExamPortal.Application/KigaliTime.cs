using System.Globalization;

namespace AucaExamPortal.Application;

public static class KigaliTime
{
    // Windows machines without ICU may not know the IANA name. Kigali is UTC+2 all year with no daylight saving.
    private static readonly TimeZoneInfo Zone =
        TimeZoneInfo.TryFindSystemTimeZoneById("Africa/Kigali", out var zone)
            ? zone
            : TimeZoneInfo.CreateCustomTimeZone("Africa/Kigali", TimeSpan.FromHours(2), "Kigali", "Central Africa Time");

    public static string Format(DateTimeOffset moment) =>
        TimeZoneInfo.ConvertTime(moment, Zone).ToString("d MMM yyyy, HH:mm", CultureInfo.InvariantCulture);

    public static string FormatDate(DateTimeOffset moment) =>
        TimeZoneInfo.ConvertTime(moment, Zone).ToString("d MMM yyyy", CultureInfo.InvariantCulture);

    public static string FormatLongDate(DateTimeOffset moment) =>
        TimeZoneInfo.ConvertTime(moment, Zone).ToString("dddd d MMMM", CultureInfo.InvariantCulture);

    public static int Hour(DateTimeOffset moment) => TimeZoneInfo.ConvertTime(moment, Zone).Hour;

    public static string FormatDay(DateTimeOffset moment) =>
        TimeZoneInfo.ConvertTime(moment, Zone).ToString("ddd d MMM", CultureInfo.InvariantCulture);

    public static string FormatTime(DateTimeOffset moment) =>
        TimeZoneInfo.ConvertTime(moment, Zone).ToString("HH:mm", CultureInfo.InvariantCulture);

    // Staff type exam times in Kigali time. This turns what they typed into an exact moment.
    public static DateTimeOffset FromLocal(DateTime kigaliDateTime) =>
        new DateTimeOffset(DateTime.SpecifyKind(kigaliDateTime, DateTimeKind.Unspecified), Zone.GetUtcOffset(kigaliDateTime)).ToUniversalTime();
}
