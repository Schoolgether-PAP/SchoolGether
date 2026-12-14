using SchoolGether.Contracts.Calendar;

namespace SchoolGether.Web.Calendar;

public static class CalendarLayout
{
    private static readonly TimeZoneInfo Lisbon = TimeZoneInfo.FindSystemTimeZoneById("Europe/Lisbon");

    public static IReadOnlyList<DateTime> Days(DateTime anchor, bool week)
    {
        var first = week ? anchor.Date : new DateTime(anchor.Year, anchor.Month, 1);
        first = first.AddDays(-(((int)first.DayOfWeek + 6) % 7));
        return Enumerable.Range(0, week ? 7 : 42).Select(offset => first.AddDays(offset)).ToArray();
    }

    public static DateTime Local(DateTimeOffset value) => TimeZoneInfo.ConvertTime(value, Lisbon).DateTime;

    public static DateTimeOffset Utc(DateTime value)
    {
        var local = DateTime.SpecifyKind(value, DateTimeKind.Unspecified);
        if (Lisbon.IsInvalidTime(local) || Lisbon.IsAmbiguousTime(local))
            throw new ArgumentException("InvalidLocalTime", nameof(value));
        return new DateTimeOffset(TimeZoneInfo.ConvertTimeToUtc(local, Lisbon));
    }

    public static bool OverlapsDay(EventResponse item, DateTime day)
        => item.Start < Utc(day.Date.AddDays(1)) && item.End > Utc(day.Date);
}
