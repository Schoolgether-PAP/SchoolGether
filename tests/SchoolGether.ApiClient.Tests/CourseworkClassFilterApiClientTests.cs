using SchoolGether.ApiClient.Coursework;
using SchoolGether.Contracts.Coursework;

namespace SchoolGether.ApiClient.Tests;

public sealed class CourseworkClassFilterApiClientTests
{
    [Fact]
    public async Task Class_query_preserves_escaped_year_unit_paging_and_positional_cancellation()
    {
        using var fixture = new SessionTestFixture();
        await fixture.Session.SignInAsync(SessionTestFixture.Credentials);
        fixture.Respond = (_, _) => Task.FromResult(SessionTestFixture.Json(new CourseworkPageResponse([], 0, 2, 30)));
        var api = new CourseworkApiClient(fixture.Http, fixture.Session);
        using var cancellation = new CancellationTokenSource();
        await api.ListAsync("2026/2027 &extra=1", 17, 2, 30, cancellation.Token, classId: 23);
        var scoped = fixture.Requests.Last();
        Assert.Equal("/api/v1/coursework?academicYear=2026%2F2027%20%26extra%3D1&page=2&pageSize=30&unitId=17&classId=23", scoped.Path);
        Assert.Equal("Bearer", scoped.Scheme);
        await api.ListAsync("2026/2027", classId:23, search:"API & 100%", status:"draft");
        Assert.Contains("&classId=23&search=API%20%26%20100%25&status=draft",fixture.Requests.Last().Path);
        await api.ListAsync("2026/2027", null, 2, 30, cancellation.Token);
        Assert.Equal("/api/v1/coursework?academicYear=2026%2F2027&page=2&pageSize=30", fixture.Requests.Last().Path);
        await api.ListAsync("2026/2027", classId: 23);
        Assert.Equal("/api/v1/coursework?academicYear=2026%2F2027&page=1&pageSize=30&classId=23", fixture.Requests.Last().Path);
        await api.ListAsync("2026/2027", classId: 23, orderBy: "dueDate");
        Assert.EndsWith("&classId=23&orderBy=dueDate", fixture.Requests.Last().Path);
    }
}
