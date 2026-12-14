using SchoolGether.ApiClient.Coursework;
using SchoolGether.Contracts.Coursework;

namespace SchoolGether.ApiClient.Tests;

public sealed class CourseworkActivityApiClientTests
{
    [Fact]
    public async Task Activity_escapes_year_uses_authorized_route_and_reads_zero_and_full_scale()
    {
        using var fixture = new SessionTestFixture();
        await fixture.Session.SignInAsync(SessionTestFixture.Credentials);
        fixture.Respond = (_, _) => Task.FromResult(SessionTestFixture.Json(new CourseworkActivityResponse("2026/2027", DateTime.UtcNow,
            0, 0, 0, 1, [], [], [new(42, "Exercício", "A", "Matemática", DateTime.UtcNow, false, 0, 0m, null, null,
                new("Numeric", "Valores", -5m, 5m, 2, null))])));
        var result = await new CourseworkApiClient(fixture.Http, fixture.Session).ActivityAsync("2026/2027");
        var request = fixture.Requests.Last();
        Assert.Equal("GET", request.Method);
        Assert.Equal("/api/v1/coursework/activity?academicYear=2026%2F2027", request.Path);
        Assert.Equal("Bearer", request.Scheme);
        Assert.Equal(0m, Assert.Single(result.Results).AssessmentNumber);
        Assert.Equal(-5m, result.Results[0].Scale!.Minimum);
        Assert.Equal(2, result.Results[0].Scale!.DecimalPlaces);
    }
}
