using SchoolGether.ApiClient.Coursework;
using SchoolGether.ApiClient.Learning;
using SchoolGether.Contracts.Coursework;
using SchoolGether.Contracts.Learning;
namespace SchoolGether.ApiClient.Tests;
public sealed class UnifiedSearchApiClientTests
{
    [Fact]
    public async Task All_years_and_deadline_append_without_changing_positional_cancellation_and_escape_queries()
    {
        using var fixture = new SessionTestFixture();
        await fixture.Session.SignInAsync(SessionTestFixture.Credentials);
        fixture.Respond = (_, _) => Task.FromResult(SessionTestFixture.Json(new CourseworkPageResponse([], 0, 1, 30)));
        using var cancellation = new CancellationTokenSource();
        await new CourseworkApiClient(fixture.Http, fixture.Session).ListAsync("2001/2002", 3, 2, 1, cancellation.Token, 4, "Math & 100%", "draft", true, "thisWeek&status=all");
        Assert.Equal("/api/v1/coursework?academicYear=2001%2F2002&page=2&pageSize=1&unitId=3&classId=4&search=Math%20%26%20100%25&status=draft&allYears=true&deadline=thisWeek%26status%3Dall", fixture.Requests.Last().Path);
        fixture.Respond = (_, _) => Task.FromResult(SessionTestFixture.Json(Array.Empty<LearningContextResponse>()));
        await new LearningContextsApiClient(fixture.Http, fixture.Session).ListAsync("2001/2002", cancellation.Token, true);
        Assert.EndsWith("academicYear=2001%2F2002&allYears=true", fixture.Requests.Last().Path);
        fixture.Respond = (_, _) => Task.FromResult(SessionTestFixture.Json(new LearningMaterialPageResponse([], 0, 1, 30)));
        await new LearningMaterialsApiClient(fixture.Http, fixture.Session).SearchAsync("2001/2002", 2, "Math & 100%", 4, 3, false, cancellation.Token, true);
        Assert.EndsWith("academicYear=2001%2F2002&page=2&search=Math%20%26%20100%25&classId=4&unitId=3&published=false&allYears=true", fixture.Requests.Last().Path);
        fixture.Respond = (_, _) => Task.FromResult(SessionTestFixture.Json(new LessonPlanPageResponse([], 0, 1, 30)));
        await new LessonPlansApiClient(fixture.Http, fixture.Session).ListAsync("2001/2002", 2, cancellation.Token, "Math & 100%", 4, 3, false, true);
        Assert.EndsWith("academicYear=2001%2F2002&page=2&search=Math%20%26%20100%25&classId=4&unitId=3&isPublished=false&allYears=true", fixture.Requests.Last().Path);
    }
}
