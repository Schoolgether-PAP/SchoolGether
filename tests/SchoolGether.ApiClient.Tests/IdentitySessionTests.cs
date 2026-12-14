using System.Net;
using System.Text.Json;
using SchoolGether.ApiClient.Identity;

namespace SchoolGether.ApiClient.Tests;

public sealed class IdentitySessionTests
{
    // Catches trusting the embedded token account or omitting the authenticated /me request.
    [Fact]
    public async Task SignInLoadsProfileFromApi()
    {
        using var fixture = new SessionTestFixture();
        var published = new List<string?>();
        fixture.Session.Changed += () => published.Add(fixture.Session.Account?.Name);

        var account = await fixture.Session.SignInAsync(SessionTestFixture.Credentials);

        Assert.Equal("Aluno", account.Name);
        Assert.Equal(SessionTestFixture.Profile, fixture.Session.Account);
        Assert.Equal(SessionTestFixture.FirstRefresh, await fixture.Store.ReadAsync(default));
        var profile = Assert.Single(fixture.Requests, request => request.Path.EndsWith("/me"));
        Assert.Equal("Bearer", profile.Scheme);
        Assert.Equal("access-1", profile.Bearer);
        Assert.Contains("Aluno", published);
    }

    // Catches keeping a previous user's profile/token when a new login is rejected.
    [Fact]
    public async Task RejectedLoginDoesNotRetainAccount()
    {
        using var fixture = new SessionTestFixture();
        await fixture.Session.SignInAsync(SessionTestFixture.Credentials);
        fixture.Respond = (_, _) => Task.FromResult(new HttpResponseMessage(HttpStatusCode.Unauthorized));

        await Assert.ThrowsAsync<SessionExpiredException>(() => fixture.Session.SignInAsync(SessionTestFixture.Credentials));

        Assert.Null(fixture.Session.Account);
        Assert.Null(await fixture.Store.ReadAsync(default));
    }

    // Adding rejected credentials must not end the already authenticated session.
    [Fact]
    public async Task RejectedAdditionalAccountPreservesCurrentSession()
    {
        using var fixture = new SessionTestFixture();
        await fixture.Session.SignInAsync(SessionTestFixture.Credentials);
        var generation = fixture.Session.Generation;
        fixture.Respond = (_, _) => Task.FromResult(new HttpResponseMessage(HttpStatusCode.Unauthorized));

        await Assert.ThrowsAsync<SessionExpiredException>(() => fixture.Session.AddAccountAsync(SessionTestFixture.Credentials));

        Assert.Equal(SessionTestFixture.Profile, fixture.Session.Account);
        Assert.Equal(generation, fixture.Session.Generation);
        Assert.Equal(SessionTestFixture.FirstRefresh, await fixture.Store.ReadAsync(default));
    }
    [Fact]
    public async Task AddingSecondAccountRetainsFirstAccountCredential()
    {
        var archive = new TestAccountArchive();
        using var fixture = new SessionTestFixture(archive);
        await fixture.Session.AddAccountAsync(SessionTestFixture.Credentials);
        var second = new SchoolGether.Contracts.Identity.AccountResponse(8, "teacher@example.test", "Professora", "Teacher", 2);
        fixture.Respond = (request, _) => Task.FromResult(request.Path.EndsWith("/login")
            ? SessionTestFixture.Json(fixture.Tokens("access-2", SessionTestFixture.SecondRefresh))
            : SessionTestFixture.Json(second));

        await fixture.Session.AddAccountAsync(new("teacher@example.test", "test-password"));

        Assert.Equal(SessionTestFixture.FirstRefresh, await archive.ReadAccountAsync(7, default));
        Assert.Equal(SessionTestFixture.SecondRefresh, await archive.ReadAccountAsync(8, default));
        Assert.Equal(second, fixture.Session.Account);
    }
    [Fact]
    public async Task SwitchValidatesSavedAccountAndRejectsLateResponse()
    {
        var archive = new TestAccountArchive();
        using var fixture = new SessionTestFixture(archive);
        await fixture.Session.AddAccountAsync(SessionTestFixture.Credentials);
        var second = new SchoolGether.Contracts.Identity.AccountResponse(8, "teacher@example.test", "Professora", "Teacher", 2);
        fixture.Respond = (request, _) => Task.FromResult(request.Path.EndsWith("/login")
            ? SessionTestFixture.Json(fixture.Tokens("access-2", SessionTestFixture.SecondRefresh))
            : SessionTestFixture.Json(second));
        await fixture.Session.AddAccountAsync(new("teacher@example.test", "test-password"));
        var started = SessionTestFixture.NewSignal();
        var release = SessionTestFixture.NewSignal();
        var late = fixture.Session.ExecuteAuthorizedAsync(async (_, _) => { started.SetResult(); await release.Task; return 42; });
        await started.Task.WaitAsync(TimeSpan.FromSeconds(10));
        fixture.Respond = (request, _) => Task.FromResult(request.Path.EndsWith("/refresh")
            ? SessionTestFixture.Json(fixture.Tokens("access-3", new string('c', 64)))
            : SessionTestFixture.Json(SessionTestFixture.Profile));

        await fixture.Session.SwitchAccountAsync(7);
        release.SetResult();

        await Assert.ThrowsAsync<SessionExpiredException>(() => late);
        Assert.Equal(SessionTestFixture.Profile, fixture.Session.Account);
        Assert.Equal(SessionTestFixture.SecondRefresh, await archive.ReadAccountAsync(8, default));
        Assert.Equal(new string('c', 64), await archive.ReadAccountAsync(7, default));
    }
    [Fact]
    public async Task SeparateSessionsReadRotatedCredentialUnderSharedLock()
    {
        var archive = new TestAccountArchive();
        using var fixture = new SessionTestFixture(archive);
        await fixture.Session.AddAccountAsync(SessionTestFixture.Credentials);
        var other = new IdentitySession(new IdentityApiClient(fixture.Http), archive, fixture.Clock);
        await other.SwitchAccountAsync(7);
        fixture.Clock.Advance(TimeSpan.FromMinutes(6));
        var expected = SessionTestFixture.SecondRefresh;
        var counter = 0;
        fixture.Respond = async (request, _) =>
        {
            if (!request.Path.EndsWith("/refresh")) return SessionTestFixture.Json(SessionTestFixture.Profile);
            using var body = JsonDocument.Parse(request.Body!);
            var supplied = body.RootElement.GetProperty("refreshToken").GetString();
            await Task.Delay(50);
            if (supplied != expected) return new HttpResponseMessage(HttpStatusCode.Unauthorized);
            var next = new string((char)('c' + counter++), 64);
            expected = next;
            return SessionTestFixture.Json(fixture.Tokens("rotated", next));
        };

        var results = await Task.WhenAll(fixture.Session.GetProfileAsync(), other.GetProfileAsync());

        Assert.Equal(2, results.Length);
        Assert.Equal(expected, await archive.ReadAccountAsync(7, default));
    }
    [Fact]
    public async Task RemovingAnotherAccountKeepsCurrentSessionAndRevokesOnlyThatAccount()
    {
        var archive = new TestAccountArchive();
        using var fixture = new SessionTestFixture(archive);
        await fixture.Session.AddAccountAsync(SessionTestFixture.Credentials);
        var second = new SchoolGether.Contracts.Identity.AccountResponse(8, "teacher@example.test", "Professora", "Teacher", 2);
        fixture.Respond = (request, _) => Task.FromResult(request.Path.EndsWith("/login")
            ? SessionTestFixture.Json(fixture.Tokens("access-2", SessionTestFixture.SecondRefresh))
            : request.Path.EndsWith("/logout") ? new HttpResponseMessage(HttpStatusCode.NoContent) : SessionTestFixture.Json(second));
        await fixture.Session.AddAccountAsync(new("teacher@example.test", "test-password"));

        Assert.True(await fixture.Session.RemoveAccountAsync(7));

        Assert.Null(await archive.ReadAccountAsync(7, default));
        Assert.Equal(SessionTestFixture.SecondRefresh, await archive.ReadAccountAsync(8, default));
        Assert.Equal(second, fixture.Session.Account);
    }
    [Fact]
    public async Task LogoutAllRemovesLocalAccountsEvenWhenServerUnavailable()
    {
        var archive = new TestAccountArchive();
        using var fixture = new SessionTestFixture(archive);
        await fixture.Session.AddAccountAsync(SessionTestFixture.Credentials);
        var second = new SchoolGether.Contracts.Identity.AccountResponse(8, "teacher@example.test", "Professora", "Teacher", 2);
        fixture.Respond = (request, _) => Task.FromResult(request.Path.EndsWith("/login")
            ? SessionTestFixture.Json(fixture.Tokens("access-2", SessionTestFixture.SecondRefresh)) : SessionTestFixture.Json(second));
        await fixture.Session.AddAccountAsync(new("teacher@example.test", "test-password"));
        fixture.Respond = (_, _) => throw new HttpRequestException("offline");

        Assert.False(await fixture.Session.SignOutAllAsync());

        Assert.Empty(await archive.ListAccountsAsync(default));
        Assert.Null(fixture.Session.Account);
    }
    [Fact]
    public async Task LoginWithoutCrossTabLocksKeepsCredentialOnlyInMemory()
    {
        var archive = new TestAccountArchive { CoordinationAvailable = false };
        using var fixture = new SessionTestFixture(archive);
        await fixture.Session.SignInAsync(SessionTestFixture.Credentials);
        fixture.Clock.Advance(TimeSpan.FromMinutes(6));

        Assert.Equal(SessionTestFixture.Profile, await fixture.Session.GetProfileAsync());
        Assert.Empty(await archive.ListAccountsAsync(default));
        Assert.Null(await archive.ReadActiveAccountAsync(default));
    }
    [Fact]
    public async Task LogoutWaitsForRotationAndRemovesTheNewestCredential()
    {
        var archive = new TestAccountArchive();
        using var fixture = new SessionTestFixture(archive);
        await fixture.Session.AddAccountAsync(SessionTestFixture.Credentials);
        fixture.Clock.Advance(TimeSpan.FromMinutes(6));
        var started = SessionTestFixture.NewSignal();
        var release = SessionTestFixture.NewSignal();
        fixture.Respond = async (request, _) =>
        {
            if (request.Path.EndsWith("/refresh")) { started.SetResult(); await release.Task; return SessionTestFixture.Json(fixture.Tokens("rotated", SessionTestFixture.SecondRefresh)); }
            return new HttpResponseMessage(HttpStatusCode.NoContent);
        };
        var refresh = fixture.Session.GetProfileAsync();
        await started.Task.WaitAsync(TimeSpan.FromSeconds(10));
        var logout = fixture.Session.SignOutAsync();
        release.SetResult();

        Assert.True(await logout);
        await Assert.ThrowsAsync<SessionExpiredException>(() => refresh);
        Assert.Null(await archive.ReadAccountAsync(7, default));
        var request = Assert.Single(fixture.Requests, item => item.Path.EndsWith("/logout"));
        using var body = JsonDocument.Parse(request.Body!);
        Assert.Equal(SessionTestFixture.SecondRefresh, body.RootElement.GetProperty("refreshToken").GetString());
    }
    [Fact]
    public async Task RejectedActivationKeepsCurrentAccountAndRevokesNewCredential()
    {
        var archive = new TestAccountArchive();
        using var fixture = new SessionTestFixture(archive);
        await fixture.Session.AddAccountAsync(SessionTestFixture.Credentials);
        var second = new SchoolGether.Contracts.Identity.AccountResponse(8, "teacher@example.test", "Professora", "Teacher", 2);
        fixture.Respond = (request, _) => Task.FromResult(request.Path.EndsWith("/login")
            ? SessionTestFixture.Json(fixture.Tokens("access-2", SessionTestFixture.SecondRefresh))
            : request.Path.EndsWith("/logout") ? new HttpResponseMessage(HttpStatusCode.NoContent) : SessionTestFixture.Json(second));

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => fixture.Session.AddAccountAsync(new("teacher@example.test", "test-password"), () => Task.FromResult(false)));

        Assert.Equal(SessionTestFixture.Profile, fixture.Session.Account);
        Assert.Null(await archive.ReadAccountAsync(8, default));
        var logout = Assert.Single(fixture.Requests, item => item.Path.EndsWith("/logout"));
        using var body = JsonDocument.Parse(logout.Body!);
        Assert.Equal(SessionTestFixture.SecondRefresh, body.RootElement.GetProperty("refreshToken").GetString());
    }

    [Fact]
    public async Task AdditionRechecksDraftGuardAfterWaitingForAccountLock()
    {
        var archive = new TestAccountArchive();
        using var fixture = new SessionTestFixture(archive);
        await fixture.Session.AddAccountAsync(SessionTestFixture.Credentials);
        var second = new SchoolGether.Contracts.Identity.AccountResponse(8, "teacher@example.test", "Professora", "Teacher", 2);
        fixture.Respond = (request, _) => Task.FromResult(request.Path.EndsWith("/login")
            ? SessionTestFixture.Json(fixture.Tokens("access-2", SessionTestFixture.SecondRefresh))
            : request.Path.EndsWith("/logout") ? new HttpResponseMessage(HttpStatusCode.NoContent) : SessionTestFixture.Json(second));
        var locked = SessionTestFixture.NewSignal();
        var release = SessionTestFixture.NewSignal();
        var holding = archive.WithAccountLockAsync(8, async () => { locked.SetResult(); await release.Task; return true; }, default);
        await locked.Task;
        var allowActivation = true;
        var addition = fixture.Session.AddAccountAsync(new("teacher@example.test", "test-password"), () => Task.FromResult(allowActivation));
        Assert.False(addition.IsCompleted);
        allowActivation = false; // A save starts while the new login waits for another tab.
        release.SetResult();
        await holding;

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => addition);

        Assert.Equal(SessionTestFixture.Profile, fixture.Session.Account);
        Assert.Null(await archive.ReadAccountAsync(8, default));
        var logout = Assert.Single(fixture.Requests, request => request.Path.EndsWith("/logout"));
        using var body = JsonDocument.Parse(logout.Body!);
        Assert.Equal(SessionTestFixture.SecondRefresh, body.RootElement.GetProperty("refreshToken").GetString());
    }
    // Catches refreshing the same rotating token twice or using the expired access token.
    [Fact]
    public async Task ExpiredConcurrentRequestsRotateOnce()
    {
        using var fixture = new SessionTestFixture();
        await fixture.Session.SignInAsync(SessionTestFixture.Credentials);
        fixture.Clock.Advance(TimeSpan.FromMinutes(5));
        var refreshStarted = SessionTestFixture.NewSignal();
        var releaseRefresh = SessionTestFixture.NewSignal();
        fixture.Respond = async (request, _) =>
        {
            if (request.Path.EndsWith("/refresh"))
            {
                refreshStarted.TrySetResult();
                await releaseRefresh.Task;
                return SessionTestFixture.Json(fixture.Tokens("access-2", SessionTestFixture.SecondRefresh));
            }
            return SessionTestFixture.Json(SessionTestFixture.Profile);
        };

        var first = fixture.Session.GetProfileAsync();
        await refreshStarted.Task.WaitAsync(TimeSpan.FromSeconds(10));
        var second = fixture.Session.GetProfileAsync();
        releaseRefresh.SetResult();
        var accounts = await Task.WhenAll(first, second);

        Assert.All(accounts, account => Assert.Equal(SessionTestFixture.Profile, account));
        var refresh = Assert.Single(fixture.Requests, request => request.Path.EndsWith("/refresh"));
        using var body = JsonDocument.Parse(refresh.Body!);
        Assert.Equal(SessionTestFixture.FirstRefresh, body.RootElement.GetProperty("refreshToken").GetString());
        Assert.Equal(SessionTestFixture.SecondRefresh, await fixture.Store.ReadAsync(default));
        Assert.All(fixture.Requests.Where(request => request.Path.EndsWith("/me")).Skip(1),
            request => Assert.Equal("access-2", request.Bearer));
        Assert.Equal(3, fixture.Requests.Count(request => request.Path.EndsWith("/me")));
    }

    // Catches preserving authentication after the refresh credential is rejected.
    [Fact]
    public async Task RejectedRefreshClearsSession()
    {
        using var fixture = new SessionTestFixture();
        await fixture.Session.SignInAsync(SessionTestFixture.Credentials);
        fixture.Clock.Advance(TimeSpan.FromMinutes(6));
        fixture.Respond = (_, _) => Task.FromResult(new HttpResponseMessage(HttpStatusCode.Unauthorized));

        await Assert.ThrowsAsync<SessionExpiredException>(() => fixture.Session.GetProfileAsync());

        Assert.Null(fixture.Session.Account);
        Assert.Null(await fixture.Store.ReadAsync(default));
    }

    // Catches discarding a still recoverable session on a transient profile transport failure.
    [Fact]
    public async Task ProfileNetworkFailurePreservesRecoverableSession()
    {
        using var fixture = new SessionTestFixture();
        await fixture.Session.SignInAsync(SessionTestFixture.Credentials);
        var respond = fixture.Respond;
        fixture.Respond = (_, _) => throw new HttpRequestException("Network unavailable");

        await Assert.ThrowsAsync<HttpRequestException>(() => fixture.Session.GetProfileAsync());

        Assert.Equal(SessionTestFixture.Profile, fixture.Session.Account);
        Assert.Equal(SessionTestFixture.FirstRefresh, await fixture.Store.ReadAsync(default));
        fixture.Respond = respond;
        Assert.Equal(SessionTestFixture.Profile, await fixture.Session.GetProfileAsync());
    }

    // Catches leaving local authentication active because remote logout could not be reached.
    [Fact]
    public async Task LogoutClearsSessionWhenApiUnavailable()
    {
        using var fixture = new SessionTestFixture();
        await fixture.Session.SignInAsync(SessionTestFixture.Credentials);
        fixture.Respond = (_, _) => throw new HttpRequestException("Network unavailable");

        Assert.False(await fixture.Session.SignOutAsync());

        Assert.Null(fixture.Session.Account);
        Assert.Null(await fixture.Store.ReadAsync(default));
        await Assert.ThrowsAsync<SessionExpiredException>(() => fixture.Session.GetProfileAsync());
    }

    // Catches a late rotation writing/publishing credentials after the user has signed out.
    [Fact]
    public async Task PendingRefreshCannotRestoreLoggedOutSession()
    {
        using var fixture = new SessionTestFixture();
        await fixture.Session.SignInAsync(SessionTestFixture.Credentials);
        fixture.Clock.Advance(TimeSpan.FromMinutes(6));
        var refreshStarted = SessionTestFixture.NewSignal();
        var releaseRefresh = SessionTestFixture.NewSignal();
        fixture.Respond = async (request, _) =>
        {
            if (request.Path.EndsWith("/refresh"))
            {
                refreshStarted.TrySetResult();
                await releaseRefresh.Task;
                return SessionTestFixture.Json(fixture.Tokens("access-2", SessionTestFixture.SecondRefresh));
            }
            return new HttpResponseMessage(HttpStatusCode.NoContent);
        };
        var profile = fixture.Session.GetProfileAsync();
        await refreshStarted.Task.WaitAsync(TimeSpan.FromSeconds(10));

        Assert.True(await fixture.Session.SignOutAsync());
        releaseRefresh.SetResult();
        await Assert.ThrowsAsync<SessionExpiredException>(() => profile);

        Assert.Null(fixture.Session.Account);
        Assert.Null(await fixture.Store.ReadAsync(default));
        Assert.Single(fixture.Requests, request => request.Path.EndsWith("/me"));
    }

    // Catches publishing an account before its rotated refresh credential is saved successfully.
    [Fact]
    public async Task StorageFailureDoesNotPublishAuthenticatedAccount()
    {
        using var fixture = new SessionTestFixture(new FailingRefreshTokenStore());
        var authenticatedPublication = false;
        fixture.Session.Changed += () => authenticatedPublication |= fixture.Session.Account is not null;

        await Assert.ThrowsAsync<IOException>(() => fixture.Session.SignInAsync(SessionTestFixture.Credentials));

        Assert.Null(fixture.Session.Account);
        Assert.Null(await fixture.Store.ReadAsync(default));
        Assert.False(authenticatedPublication);
    }

    // Catches requiring a password on startup or trusting the account embedded in refresh responses.
    [Fact]
    public async Task RestoreUsesSavedRefreshWithoutPassword()
    {
        using var fixture = new SessionTestFixture();
        await fixture.Store.WriteAsync(SessionTestFixture.FirstRefresh, default);

        var restored = await fixture.Session.RestoreAsync();

        Assert.Equal(SessionTestFixture.Profile, restored);
        Assert.Equal(SessionTestFixture.Profile, fixture.Session.Account);
        Assert.DoesNotContain(fixture.Requests, request => request.Path.EndsWith("/login"));
        var refresh = Assert.Single(fixture.Requests, request => request.Path.EndsWith("/refresh"));
        using var body = JsonDocument.Parse(refresh.Body!);
        Assert.Equal(SessionTestFixture.FirstRefresh, body.RootElement.GetProperty("refreshToken").GetString());
        Assert.False(body.RootElement.TryGetProperty("password", out _));
        Assert.Equal(SessionTestFixture.SecondRefresh, await fixture.Store.ReadAsync(default));
        Assert.Equal("access-2", Assert.Single(fixture.Requests, request => request.Path.EndsWith("/me")).Bearer);
    }

    // Catches retrying an unauthorized profile indefinitely or leaving rejected authentication active.
    [Fact]
    public async Task UnauthorizedProfileRetriesOnlyOnce()
    {
        using var fixture = new SessionTestFixture();
        await fixture.Session.SignInAsync(SessionTestFixture.Credentials);
        fixture.Respond = (request, _) => Task.FromResult(request.Path.EndsWith("/refresh")
            ? SessionTestFixture.Json(fixture.Tokens("access-2", SessionTestFixture.SecondRefresh))
            : new HttpResponseMessage(HttpStatusCode.Unauthorized));

        await Assert.ThrowsAsync<SessionExpiredException>(() => fixture.Session.GetProfileAsync());

        Assert.Equal(3, fixture.Requests.Count(request => request.Path.EndsWith("/me")));
        Assert.Single(fixture.Requests, request => request.Path.EndsWith("/refresh"));
        Assert.Equal(new[] { "access-1", "access-2" }, fixture.Requests
            .Where(request => request.Path.EndsWith("/me")).Skip(1).Select(request => request.Bearer));
        Assert.Null(fixture.Session.Account);
        Assert.Null(await fixture.Store.ReadAsync(default));
    }

    // Catches retrying with a rejected access token or rotating a refresh token more than once.
    [Fact]
    public async Task AuthorizedOperationRefreshesAndRetriesOnceAfterUnauthorized()
    {
        using var fixture = new SessionTestFixture();
        await fixture.Session.SignInAsync(SessionTestFixture.Credentials);
        var attempts = new List<string>();

        var result = await fixture.Session.ExecuteAuthorizedAsync((token, _) =>
        {
            attempts.Add(token);
            if (attempts.Count == 1)
                throw new IdentityApiException(HttpStatusCode.Unauthorized, null, null);
            return Task.FromResult(42);
        });

        Assert.Equal(42, result);
        Assert.Equal(new[] { "access-1", "access-2" }, attempts);
        Assert.Single(fixture.Requests, request => request.Path.EndsWith("/refresh"));
        Assert.Equal(SessionTestFixture.SecondRefresh, await fixture.Store.ReadAsync(default));
    }

    [Theory]
    [InlineData(HttpStatusCode.Forbidden)]
    [InlineData(HttpStatusCode.Conflict)]
    public async Task AuthorizedOperationPreservesSessionOnPermissionOrVersionFailure(HttpStatusCode status)
    {
        using var fixture = new SessionTestFixture();
        await fixture.Session.SignInAsync(SessionTestFixture.Credentials);

        var error = await Assert.ThrowsAsync<IdentityApiException>(() => fixture.Session.ExecuteAuthorizedAsync<int>(
            (_, _) => throw new IdentityApiException(status, "Denied", "trace-7")));

        Assert.Equal(status, error.StatusCode);
        Assert.Equal("trace-7", error.TraceId);
        Assert.Equal(SessionTestFixture.Profile, fixture.Session.Account);
        Assert.Equal(SessionTestFixture.FirstRefresh, await fixture.Store.ReadAsync(default));
        Assert.DoesNotContain(fixture.Requests, request => request.Path.EndsWith("/refresh"));
    }

    // Catches completing a late administrative response after local logout.
    [Fact]
    public async Task AuthorizedOperationRejectsLateResponseAfterSignOut()
    {
        using var fixture = new SessionTestFixture();
        await fixture.Session.SignInAsync(SessionTestFixture.Credentials);
        var started = SessionTestFixture.NewSignal();
        var release = SessionTestFixture.NewSignal();
        var operation = fixture.Session.ExecuteAuthorizedAsync(async (_, _) =>
        {
            started.SetResult();
            await release.Task;
            return 42;
        });
        await started.Task.WaitAsync(TimeSpan.FromSeconds(10));

        await fixture.Session.SignOutAsync();
        release.SetResult();

        await Assert.ThrowsAsync<SessionExpiredException>(() => operation);
        Assert.Null(fixture.Session.Account);
        Assert.Null(await fixture.Store.ReadAsync(default));
    }

    // Catches returning an old network failure to the view after the session changed.
    [Fact]
    public async Task AuthorizedOperationRejectsLateTransportFailureAfterSignOut()
    {
        using var fixture = new SessionTestFixture();
        await fixture.Session.SignInAsync(SessionTestFixture.Credentials);
        var started = SessionTestFixture.NewSignal();
        var release = SessionTestFixture.NewSignal();
        var operation = fixture.Session.ExecuteAuthorizedAsync<int>(async (_, _) =>
        {
            started.SetResult();
            await release.Task;
            throw new HttpRequestException("Network unavailable");
        });
        await started.Task.WaitAsync(TimeSpan.FromSeconds(10));

        await fixture.Session.SignOutAsync();
        release.SetResult();

        await Assert.ThrowsAsync<SessionExpiredException>(() => operation);
    }

    [Fact]
    public async Task AuthorizedOperationPreservesTransportFailureForCurrentSession()
    {
        using var fixture = new SessionTestFixture();
        await fixture.Session.SignInAsync(SessionTestFixture.Credentials);

        var error = await Assert.ThrowsAsync<HttpRequestException>(() => fixture.Session.ExecuteAuthorizedAsync<int>(
            (_, _) => throw new HttpRequestException("Network unavailable")));

        Assert.Equal("Network unavailable", error.Message);
        Assert.Equal(SessionTestFixture.Profile, fixture.Session.Account);
        Assert.Equal(SessionTestFixture.FirstRefresh, await fixture.Store.ReadAsync(default));
    }

    // Catches the same stale-error leak on the retry after a 401 refresh.
    [Fact]
    public async Task AuthorizedRetryRejectsLateFailureAfterSignOut()
    {
        using var fixture = new SessionTestFixture();
        await fixture.Session.SignInAsync(SessionTestFixture.Credentials);
        var retryStarted = SessionTestFixture.NewSignal();
        var release = SessionTestFixture.NewSignal();
        var operation = fixture.Session.ExecuteAuthorizedAsync<int>(async (token, _) =>
        {
            if (token == "access-1") throw new IdentityApiException(HttpStatusCode.Unauthorized, null, null);
            retryStarted.SetResult();
            await release.Task;
            throw new IdentityApiException(HttpStatusCode.Forbidden, "Denied", "trace-8");
        });
        await retryStarted.Task.WaitAsync(TimeSpan.FromSeconds(10));

        await fixture.Session.SignOutAsync();
        release.SetResult();

        await Assert.ThrowsAsync<SessionExpiredException>(() => operation);
        Assert.Single(fixture.Requests, request => request.Path.EndsWith("/refresh"));
    }

    [Fact]
    public async Task AuthorizedOperationPropagatesCancellation()
    {
        using var fixture = new SessionTestFixture();
        await fixture.Session.SignInAsync(SessionTestFixture.Credentials);
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => fixture.Session.ExecuteAuthorizedAsync(
            (_, _) => Task.FromResult(42), cancellation.Token));
    }
}
