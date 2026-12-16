using System.Net;
using SchoolGether.ApiClient.Identity;

namespace SchoolGether.ApiClient.Tests;

public sealed class ProfilePhotoApiClientTests
{
    [Fact]
    public async Task Photo_uses_authorized_self_route_and_refreshes_expired_access()
    {
        using var fixture = new SessionTestFixture();
        await fixture.Session.SignInAsync(SessionTestFixture.Credentials);
        fixture.Respond = (request, _) => Task.FromResult(request.Path.EndsWith("/refresh")
            ? SessionTestFixture.Json(fixture.Tokens("access-2", SessionTestFixture.SecondRefresh))
            : request.Bearer == "access-1" ? new(HttpStatusCode.Unauthorized)
            : Photo());
        var client = new ProfilePhotoApiClient(fixture.Http, fixture.Session);
        var photo = await client.GetAsync();
        Assert.Equal(new byte[] { 137, 80, 78, 71 }, photo!.Bytes);
        Assert.Equal("image/png", photo.ContentType);
        Assert.Equal(new[] { "access-1", "access-2" }, fixture.Requests.Where(x => x.Path.EndsWith("/photo")).Select(x => x.Bearer));
        Assert.Null(fixture.Http.DefaultRequestHeaders.Authorization);
    }
    [Fact]
    public async Task Missing_photo_is_an_empty_result_and_active_content_is_rejected()
    {
        using var fixture = new SessionTestFixture(); await fixture.Session.SignInAsync(SessionTestFixture.Credentials);
        var client = new ProfilePhotoApiClient(fixture.Http, fixture.Session);
        fixture.Respond = (_, _) => Task.FromResult(new HttpResponseMessage(HttpStatusCode.NotFound));
        Assert.Null(await client.GetAsync());
        fixture.Respond = (_, _) => Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent("<svg/>") });
        await Assert.ThrowsAsync<HttpRequestException>(() => client.GetAsync());
    }
    private static HttpResponseMessage Photo()
    {
        var response = new HttpResponseMessage(HttpStatusCode.OK) { Content = new ByteArrayContent([137,80,78,71]) };
        response.Content.Headers.ContentType = new("image/png"); return response;
    }
}
