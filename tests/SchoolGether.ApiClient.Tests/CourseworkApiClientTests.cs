using System.Text.Json;
using SchoolGether.ApiClient.Coursework;
using SchoolGether.Contracts.Coursework;
namespace SchoolGether.ApiClient.Tests;
public sealed class CourseworkApiClientTests
{
    [Fact] public async Task Assessment_route_preserves_zero_and_expected_version()
    {
        using var f=new SessionTestFixture();await f.Session.SignInAsync(SessionTestFixture.Credentials);
        f.Respond=(_,_)=>Task.FromResult(SessionTestFixture.Json(new CourseworkSubmissionResponse(7,"Resposta",DateTime.UtcNow,false,null,4,AssessmentNumber:0m)));
        var api=new CourseworkApiClient(f.Http,f.Session);var result=await api.AssessAsync(9,7,new(3,0m,null,null));
        Assert.Equal(0m,result.AssessmentNumber);var sent=f.Requests.Last();Assert.Equal("Bearer",sent.Scheme);Assert.Equal("/api/v1/coursework/9/submissions/7/assessment",sent.Path);
        using var body=JsonDocument.Parse(sent.Body!);Assert.Equal(0m,body.RootElement.GetProperty("number").GetDecimal());Assert.Equal(3,body.RootElement.GetProperty("rowVersion").GetInt64());
        await api.RemoveAssessmentAsync(9,7,4);Assert.EndsWith("/assessment/remove",f.Requests.Last().Path);
    }
    [Fact]
    public async Task File_upload_preserves_version_key_and_private_submission_route()
    {
        using var f = new SessionTestFixture(); await f.Session.SignInAsync(SessionTestFixture.Credentials);
        var key = Guid.NewGuid();
        f.Respond = (_, _) => Task.FromResult(SessionTestFixture.Json(new CourseworkSubmissionResponse(7, "", null, false, null, 3, File: new("resposta.pdf", "application/pdf", 12))));
        var api = new CourseworkApiClient(f.Http, f.Session);
        await api.UploadSubmissionFileAsync(9, 2, key, "resposta.pdf", _ => Task.FromResult<Stream>(new MemoryStream("%PDF-fixture"u8.ToArray())));
        var request = f.Requests.Last();
        Assert.Equal("/api/v1/coursework/9/submission/file", request.Path); Assert.Equal("Bearer", request.Scheme); Assert.Contains(key.ToString(), request.Body); Assert.Contains("rowVersion", request.Body);
        f.Respond = (_, _) => Task.FromResult(new System.Net.Http.HttpResponseMessage(System.Net.HttpStatusCode.OK) { Content = new ByteArrayContent("%PDF-fixture"u8.ToArray()) });
        await api.DownloadFileAsync(9, true, 7);
        Assert.Equal("/api/v1/coursework/9/submissions/7/file", f.Requests.Last().Path);
        Assert.Equal("Bearer", f.Requests.Last().Scheme);
    }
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
