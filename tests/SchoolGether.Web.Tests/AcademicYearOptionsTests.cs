using SchoolGether.Web.Learning;

namespace SchoolGether.Web.Tests;

public sealed class AcademicYearOptionsTests
{
    [Theory]
    [InlineData(2026, 8, "2025/2026")]
    [InlineData(2026, 9, "2026/2027")]
    public void Current_year_changes_in_september(int year, int month, string expected)
        => Assert.Equal(expected, AcademicYearOptions.Current(new DateOnly(year, month, 1)));

    [Fact]
    public void Options_include_past_years_and_keep_an_older_selected_context()
    {
        var values = AcademicYearOptions.List("2001/2002", new DateOnly(2026, 12, 4));
        Assert.Contains("2026/2027", values);
        Assert.Contains("2025/2026", values);
        Assert.Contains("2024/2025", values);
        Assert.Contains("2001/2002", values);
        Assert.Equal(values.OrderDescending(StringComparer.Ordinal), values);
        Assert.Equal(values.Count, values.Distinct().Count());
    }

    [Theory]
    [InlineData("2025/2027")]
    [InlineData("0000/0001")]
    [InlineData("9999/10000")]
    [InlineData("<script>")]
    public void Invalid_selected_values_are_not_added(string invalid)
        => Assert.DoesNotContain(invalid, AcademicYearOptions.List(invalid, new DateOnly(2026, 12, 4)));
}
