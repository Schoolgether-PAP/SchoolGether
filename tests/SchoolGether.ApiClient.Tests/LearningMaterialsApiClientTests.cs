using System.Net;
using System.Text.Json;
using SchoolGether.ApiClient.Identity;
using SchoolGether.ApiClient.Learning;
using SchoolGether.Contracts.Learning;
namespace SchoolGether.ApiClient.Tests;
public sealed class LearningMaterialsApiClientTests
{
    [Fact]
    public async Task Search_passes_encoded_filters_and_detail_uses_authenticated_route()
    {
        using var f = new SessionTestFixture(); await f.Session.SignInAsync(SessionTestFixture.Credentials);
        var api = new LearningMaterialsApiClient(f.Http, f.Session);
        f.Respond = (_, _) => Task.FromResult(SessionTestFixture.Json(new LearningMaterialPageResponse([], 0, 2, 30)));
        await api.SearchAsync("2026/2027", 2, "ficha & revisão", 12, 4, false);
        var query = f.Requests.Last();
        Assert.Equal("Bearer", query.Scheme);
        Assert.Contains("search=ficha%20%26%20revis%C3%A3o", query.Path);
        Assert.Contains("classId=12&unitId=4&published=false", query.Path);
        Assert.Contains("page=2", query.Path);
        f.Respond = (_, _) => Task.FromResult(SessionTestFixture.Json(new LearningMaterialResponse(9, Guid.NewGuid(), 1, 12, 4, "2026/2027", "Ficha", null, null, false, false, 1)));
        Assert.Equal(9, (await api.GetAsync(9)).Id);
        Assert.Equal("/api/v1/learning/materials/9", f.Requests.Last().Path);
    }
    [Fact]
    public async Task File_upload_reopens_stream_after_refresh_and_preserves_operation_key()
    {
        using var f = new SessionTestFixture(); await f.Session.SignInAsync(SessionTestFixture.Credentials);
        var key = Guid.NewGuid(); var attempts = 0; var opened = 0;
        f.Respond = (request, _) => Task.FromResult(request.Path.EndsWith("/refresh") ? SessionTestFixture.Json(f.Tokens("new-access")) : ++attempts == 1 ? new HttpResponseMessage(HttpStatusCode.Unauthorized) : SessionTestFixture.Json(new LearningMaterialResponse(4, Guid.NewGuid(), 1, 2, 3, "2026/2027", "Ficha", null, null, false, false, 2, new("ficha.pdf", "application/pdf", 12))));
        var api = new LearningMaterialsApiClient(f.Http, f.Session);
        var result = await api.UploadAsync(4, 1, key, "ficha.pdf", _ => { opened++; return Task.FromResult<Stream>(new MemoryStream("%PDF-fixture"u8.ToArray())); });
        Assert.NotNull(result.File); Assert.Equal(2, opened);
        var uploads = f.Requests.Where(x => x.Path.EndsWith("/4/file")).ToArray(); Assert.Equal(2, uploads.Length);
        Assert.All(uploads, x => { Assert.Equal("Bearer", x.Scheme); Assert.Contains(key.ToString(), x.Body); Assert.Contains("rowVersion", x.Body); Assert.DoesNotContain("access", x.Path); });
    }

    [Fact]
    public async Task Download_returns_bytes_through_authorized_endpoint()
    {
        using var f = new SessionTestFixture(); await f.Session.SignInAsync(SessionTestFixture.Credentials);
        var bytes = "%PDF-fixture"u8.ToArray();
        f.Respond = (_, _) => Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new ByteArrayContent(bytes) });
        var result = await new LearningMaterialsApiClient(f.Http, f.Session).DownloadAsync(4);
        Assert.Equal(bytes, result.Content);
        Assert.Equal("Bearer", f.Requests.Last().Scheme); Assert.Equal("/api/v1/learning/materials/4/file", f.Requests.Last().Path);
    }
    [Fact] public async Task Create_and_update_preserve_key_version_and_publish_state()
    {
        using var f = new SessionTestFixture(); await f.Session.SignInAsync(SessionTestFixture.Credentials);
        var key = Guid.NewGuid();
        f.Respond = (_, _) => Task.FromResult(SessionTestFixture.Json(new LearningMaterialResponse(4, key, 1, 2, 3, "2026/2027", "Ficha", "Texto", "https://example.org/", true, false, 2)));
        var api = new LearningMaterialsApiClient(f.Http, f.Session);
        var result = await api.CreateAsync(new(key, 1, 2, 3, "2026/2027", "Ficha", "Texto", "https://example.org/", true)); Assert.Equal(key, result.ClientId);
        var create = Assert.Single(f.Requests, x => x.Path.EndsWith("materials")); using var json = JsonDocument.Parse(create.Body!); Assert.Equal(key, json.RootElement.GetProperty("clientId").GetGuid()); Assert.False(json.RootElement.TryGetProperty("institutionId", out _));
        await api.UpdateAsync(4, new(2, "Ficha", "Texto", "https://example.org/", true)); var update = Assert.Single(f.Requests, x => x.Method == "PUT"); using var body = JsonDocument.Parse(update.Body!); Assert.Equal(2, body.RootElement.GetProperty("rowVersion").GetInt64()); Assert.True(body.RootElement.GetProperty("isPublished").GetBoolean());
        f.Respond = (_, _) => Task.FromResult(new HttpResponseMessage(HttpStatusCode.Conflict)); var ex = await Assert.ThrowsAsync<IdentityApiException>(() => api.ArchiveAsync(4, 1)); Assert.Equal(HttpStatusCode.Conflict, ex.StatusCode);
    }
}
