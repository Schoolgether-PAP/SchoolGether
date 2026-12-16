using System.Net;
using System.Net.Http.Json;
using SchoolGether.ApiClient.Identity;
using SchoolGether.Contracts.Identity;
using SchoolGether.Web.Identity;

namespace SchoolGether.Web.Tests;

public sealed class ProfilePhotoStateTests
{
    [Fact]
    public async Task Upload_reloads_saved_bytes_delete_clears_and_new_account_never_reuses_previous_avatar()
    {
        using var server = new PhotoServer(); using var http = new HttpClient(server) { BaseAddress = new("https://example.test/") };
        var session = new IdentitySession(new IdentityApiClient(http), new MemoryRefreshTokenStore(), TimeProvider.System);
        await session.SignInAsync(new("one@example.test", "password"));
        using var state = new ProfilePhotoState(session, new ProfilePhotoApiClient(http, session));
        await state.LoadAsync(); Assert.Null(state.Source);
        await state.UploadAsync([137,80,78,71]); Assert.Equal("data:image/png;base64,iVBORw==", state.Source);
        // Failed validation leaves the old persisted/avatar bytes intact.
        server.RejectUpload = true;
        await Assert.ThrowsAsync<IdentityApiException>(() => state.UploadAsync([1]));
        Assert.Equal("data:image/png;base64,iVBORw==", state.Source);
        await state.DeleteAsync(); Assert.Null(state.Source);
        server.RejectUpload = false;
        await state.UploadAsync([137,80,78,71]);
        await session.SignInAsync(new("two@example.test", "password"));
        Assert.Null(state.Source);
        await state.LoadAsync(); Assert.Null(state.Source);
    }

    [Fact]
    public async Task A_late_photo_response_after_sign_out_cannot_restore_the_avatar()
    {
        using var server = new PhotoServer(); using var http = new HttpClient(server) { BaseAddress = new("https://example.test/") };
        var session = new IdentitySession(new IdentityApiClient(http), new MemoryRefreshTokenStore(), TimeProvider.System);
        await session.SignInAsync(new("one@example.test", "password"));
        using var state = new ProfilePhotoState(session, new ProfilePhotoApiClient(http, session));
        server.Bytes = [137,80,78,71];
        server.ReadStarted = new(TaskCreationOptions.RunContinuationsAsynchronously);
        server.ReleaseRead = new(TaskCreationOptions.RunContinuationsAsynchronously);
        var pending = state.LoadAsync(); await server.ReadStarted.Task;
        await session.SignOutAsync(); Assert.Null(state.Source);
        server.ReleaseRead.SetResult();
        await Assert.ThrowsAsync<SessionExpiredException>(() => pending);
        Assert.Null(state.Source);
    }

    [Fact]
    public async Task A_failed_initial_read_can_be_retried_without_recreating_the_session()
    {
        using var server = new PhotoServer(); using var http = new HttpClient(server) { BaseAddress = new("https://example.test/") };
        var session = new IdentitySession(new IdentityApiClient(http), new MemoryRefreshTokenStore(), TimeProvider.System);
        await session.SignInAsync(new("one@example.test", "password"));
        using var state = new ProfilePhotoState(session, new ProfilePhotoApiClient(http, session));
        server.ReadFailure = true;
        await Assert.ThrowsAsync<IdentityApiException>(() => state.LoadAsync());
        server.ReadFailure = false; server.Bytes = [137,80,78,71];
        await state.LoadAsync(); Assert.Equal("data:image/png;base64,iVBORw==", state.Source);
    }

    private sealed class PhotoServer : HttpMessageHandler
    {
        private AccountResponse account = new(7, "one@example.test", "Pessoa", "Student", 2);
        public byte[]? Bytes;
        public bool RejectUpload, ReadFailure;
        public TaskCompletionSource? ReadStarted, ReleaseRead;
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            var path = request.RequestUri!.AbsolutePath;
            if (path.EndsWith("/login"))
            {
                var login = (await request.Content!.ReadFromJsonAsync<LoginRequest>(ct))!;
                account = account with { Id = login.Email == "one@example.test" ? 7 : 8, Email = login.Email };
                if (account.Id == 8) Bytes = null;
                return Json(new TokenResponse("access", DateTime.UtcNow.AddMinutes(5), new string('a',64), DateTime.UtcNow.AddDays(1), account));
            }
            if (path.EndsWith("/me")) return Json(account);
            if (path.EndsWith("/logout")) return new(HttpStatusCode.NoContent);
            Assert.EndsWith("/identity/photo", path); Assert.Equal("Bearer", request.Headers.Authorization?.Scheme);
            if (request.Method == HttpMethod.Put)
            {
                if (RejectUpload) return new(HttpStatusCode.BadRequest);
                Bytes = await request.Content!.ReadAsByteArrayAsync(ct); return new(HttpStatusCode.NoContent);
            }
            if (request.Method == HttpMethod.Delete) { Bytes = null; return new(HttpStatusCode.NoContent); }
            if (ReadFailure) return new(HttpStatusCode.ServiceUnavailable);
            if (ReadStarted is not null) { ReadStarted.TrySetResult(); await ReleaseRead!.Task; }
            if (Bytes is null) return new(HttpStatusCode.NotFound);
            var result = new HttpResponseMessage(HttpStatusCode.OK) { Content = new ByteArrayContent(Bytes) };
            result.Content.Headers.ContentType = new("image/png"); return result;
        }
        private static HttpResponseMessage Json<T>(T body) => new(HttpStatusCode.OK) { Content = JsonContent.Create(body) };
    }
}
