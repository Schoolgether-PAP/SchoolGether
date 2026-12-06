using System.Text.Json;
using SchoolGether.ApiClient.Coursework;
using SchoolGether.Contracts.Coursework;
namespace SchoolGether.ApiClient.Tests;
public sealed class CourseworkApiClientTests
{
    [Fact]
    public async Task Filter_and_submission_requests_preserve_context_paging_versions_and_key()
    {
        using var f = new SessionTestFixture(); await f.Session.SignInAsync(SessionTestFixture.Credentials);
        var api = new CourseworkApiClient(f.Http, f.Session);
        f.Respond = (_, _) => Task.FromResult(SessionTestFixture.Json(new CourseworkPageResponse([], 0, 3, 10)));
        await api.ListAsync("2026/2027", 17, 3, 10);
        var list = Assert.Single(f.Requests, x => x.Method == "GET" && x.Path.StartsWith("/api/v1/coursework?"));
        Assert.Equal("/api/v1/coursework?academicYear=2026%2F2027&page=3&pageSize=10&unitId=17", list.Path);
        Assert.Equal("Bearer", list.Scheme);
        var key = Guid.NewGuid();
        f.Respond = (_, _) => Task.FromResult(SessionTestFixture.Json(new CourseworkSubmissionResponse(7, "resposta", DateTime.UtcNow, true, null, 5)));
        await api.SubmitAsync(9, 4, key);
        var submit = Assert.Single(f.Requests, x => x.Path.EndsWith("/9/submission/submit"));
        using var json = JsonDocument.Parse(submit.Body!);
        Assert.Equal(4, json.RootElement.GetProperty("rowVersion").GetInt64());
        Assert.Equal(key, json.RootElement.GetProperty("clientId").GetGuid());
        Assert.False(json.RootElement.TryGetProperty("studentId", out _));
        await api.FeedbackAsync(9, 7, 5, "Comentário");
        var feedback = Assert.Single(f.Requests, x => x.Path.EndsWith("/9/submissions/7/feedback"));
        using var body = JsonDocument.Parse(feedback.Body!);
        Assert.Equal(5, body.RootElement.GetProperty("rowVersion").GetInt64());
        Assert.Equal("Comentário", body.RootElement.GetProperty("text").GetString());
    }
}
