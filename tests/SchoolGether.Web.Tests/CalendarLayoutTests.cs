using SchoolGether.Contracts.Calendar;
using SchoolGether.Web.Calendar;

namespace SchoolGether.Web.Tests;

public sealed class CalendarLayoutTests
{
    [Fact]
    public void Month_and_week_begin_on_Monday_and_cover_the_visible_days()
    {
        var month = CalendarLayout.Days(new DateTime(2026, 12, 11), false);
        Assert.Equal(42, month.Count);
        Assert.Equal(new DateTime(2026, 11, 30), month[0]);
        Assert.Equal(new DateTime(2027, 1, 10), month[^1]);
        var week = CalendarLayout.Days(new DateTime(2026, 12, 11), true);
        Assert.Equal(7, week.Count);
        Assert.Equal(new DateTime(2026, 12, 7), week[0]);
        Assert.Equal(new DateTime(2026, 12, 13), week[^1]);
    }

    [Fact]
    public void Multi_day_events_use_exclusive_end_and_Lisbon_day_boundaries()
    {
        var day = new DateTime(2027, 3, 28);
        Assert.Equal(TimeSpan.FromHours(23), CalendarLayout.Utc(day.AddDays(1)) - CalendarLayout.Utc(day));
        var item = new EventResponse(1, "Visita", null, null, CalendarLayout.Utc(day.AddHours(20)), CalendarLayout.Utc(day.AddDays(1)), "Published", 1, 1);
        Assert.True(CalendarLayout.OverlapsDay(item, day));
        Assert.False(CalendarLayout.OverlapsDay(item, day.AddDays(1)));
        Assert.True(CalendarLayout.OverlapsDay(item with { End = CalendarLayout.Utc(day.AddDays(1).AddHours(2)) }, day.AddDays(1)));
    }

    [Theory]
    [InlineData(2027, 3, 28, 1, 30)]
    [InlineData(2027, 10, 31, 1, 30)]
    public void Nonexistent_or_repeated_clock_times_are_not_silently_converted(int year, int month, int day, int hour, int minute)
        => Assert.Throws<ArgumentException>(() => CalendarLayout.Utc(new DateTime(year, month, day, hour, minute, 0)));
}
