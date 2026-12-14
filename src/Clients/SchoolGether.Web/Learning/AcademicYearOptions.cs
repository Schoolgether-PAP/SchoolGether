using System.Globalization;

namespace SchoolGether.Web.Learning;

public static class AcademicYearOptions
{
    public static string Current(DateOnly date)
    {
        var start = date.Month >= 9 ? date.Year : Math.Max(1, date.Year - 1);
        return Format(Math.Min(start, 9998));
    }

    // These are filter choices, not a claim that the institution has records in each year.
    public static IReadOnlyList<string> List(string? selected, DateOnly date)
    {
        var current = int.Parse(Current(date).AsSpan(0, 4), CultureInfo.InvariantCulture);
        var starts = Enumerable.Range(Math.Max(1, current - 10), Math.Min(9998, current + 1) - Math.Max(1, current - 10) + 1).ToHashSet();
        if (selected is { Length: 9 } && selected[4] == '/' &&
            int.TryParse(selected.AsSpan(0, 4), NumberStyles.None, CultureInfo.InvariantCulture, out var first) &&
            first is >= 1 and < 9999 && selected == Format(first)) starts.Add(first);
        return starts.OrderDescending().Select(Format).ToArray();
    }

    private static string Format(int start) => FormattableString.Invariant($"{start:D4}/{start + 1:D4}");
}
