using System.Net;
using SchoolGether.Contracts.Identity;

namespace SchoolGether.ApiClient.Identity;

public sealed class IdentitySession
{
    private readonly IdentityApiClient api;
    private readonly IRefreshTokenStore store;
    private readonly TimeProvider timeProvider;
    public IdentitySession(IdentityApiClient api, IRefreshTokenStore store, TimeProvider timeProvider)
    {
        this.api = api; this.store = store; this.timeProvider = timeProvider;
        if (store is IAccountArchive archive) archive.AccountRemoved += AccountRemoved;
    }
    private void AccountRemoved(int id)
    {
        if (Account?.Id == id) _ = ClearAsync(Generation, CancellationToken.None);
    }
    // O bloqueio local protege armazenamento e estado; nunca abrange pedidos HTTP.
    private readonly SemaphoreSlim stateGate = new(1, 1);
    private readonly SemaphoreSlim refreshGate = new(1, 1);
    private long generation;
    private TokenResponse? tokens;
    private string? refreshToken;
    private AccountResponse? account;
    private bool ephemeralSession;

    public AccountResponse? Account => Volatile.Read(ref account);
    public long Generation => Interlocked.Read(ref generation);
    public event Action? Changed;
    public bool RevocationUnconfirmed { get; private set; }

    public async Task<AccountResponse> SignInAsync(LoginRequest request, CancellationToken cancellationToken = default)
    {
        if (store is IAccountArchive) return await AddAccountAsync(request, cancellationToken);
        var (currentGeneration, _) = await ClearAsync(null, cancellationToken);
        TokenResponse response;
        try
        {
            response = await api.LoginAsync(request, cancellationToken);
        }
        catch (IdentityApiException exception) when (IsAuthenticationRejected(exception))
        {
            throw new SessionExpiredException();
        }
        await SaveTokensAsync(currentGeneration, response, cancellationToken);
        return await LoadProfileAsync(currentGeneration, cancellationToken);
    }

    public Task<AccountResponse> AddAccountAsync(LoginRequest request, CancellationToken cancellationToken = default)
        => AddAccountAsync(request, null, cancellationToken);

    public async Task<AccountResponse> AddAccountAsync(LoginRequest request, Func<Task<bool>>? beforeActivation, CancellationToken cancellationToken = default)
    {
        var state = await ReadStateAsync(cancellationToken);
        TokenResponse? issued = null;
        AccountResponse profile;
        try
        {
            issued = await api.LoginAsync(request, cancellationToken);
            profile = await api.GetMeAsync(issued.AccessToken, cancellationToken);
        }
        catch (Exception exception)
        {
            if (issued is not null)
            {
                try { await api.LogoutAsync(new RefreshRequest(issued.RefreshToken), cancellationToken); }
                catch (HttpRequestException) { }
                catch (OperationCanceledException) { }
            }
            if (exception is IdentityApiException rejected && IsAuthenticationRejected(rejected)) throw new SessionExpiredException();
            throw;
        }
        var response = issued;

        var coordinated = store is not IAccountArchive candidate || await candidate.CanCoordinateAsync(cancellationToken);
        async Task<bool> ActivateAsync()
        {
            // A different tab may hold this lock while the current editor starts saving.
            if (beforeActivation is not null && !await beforeActivation()) throw new OperationCanceledException();
            await stateGate.WaitAsync(cancellationToken);
            try
            {
                EnsureGeneration(state.Generation);
                if (store is IAccountArchive archive && coordinated)
                {
                    await archive.SaveAccountAsync(profile, response.RefreshToken, cancellationToken);
                    await archive.SetActiveAccountAsync(profile.Id, cancellationToken);
                }
                else if (store is not IAccountArchive) await store.WriteAsync(response.RefreshToken, cancellationToken);
                RevocationUnconfirmed = false;
                ephemeralSession = !coordinated;
                generation++;
                tokens = response;
                refreshToken = response.RefreshToken;
                Volatile.Write(ref account, profile);
                return true;
            }
            finally { stateGate.Release(); }
        }
        try
        {
            if (store is IAccountArchive accountArchive && coordinated)
                await accountArchive.WithAccountLockAsync(profile.Id, ActivateAsync, cancellationToken);
            else await ActivateAsync();
        }
        catch
        {
            try { await api.LogoutAsync(new RefreshRequest(response.RefreshToken), cancellationToken); }
            catch (HttpRequestException) { }
            catch (OperationCanceledException) { }
            throw;
        }
        Changed?.Invoke();
        return profile;
    }

    public Task<AccountResponse> SwitchAccountAsync(int id, CancellationToken cancellationToken = default)
        => SwitchAccountAsync(id, null, cancellationToken);

    public async Task<AccountResponse> SwitchAccountAsync(int id, Func<Task<bool>>? beforeActivation, CancellationToken cancellationToken = default)
    {
        if (store is not IAccountArchive archive) throw new NotSupportedException();
        var state = await ReadStateAsync(cancellationToken);
        var profile = await archive.WithAccountLockAsync(id, async () =>
        {
            var saved = await archive.ReadAccountAsync(id, cancellationToken);
            var metadata = (await archive.ListAccountsAsync(cancellationToken)).FirstOrDefault(item => item.Id == id);
            if (saved is null || metadata is null) throw new SessionExpiredException();
            TokenResponse response;
            AccountResponse verified;
            try
            {
                response = await api.RefreshAsync(new RefreshRequest(saved), cancellationToken);
                // Rotation must be durable even if profile validation encounters a network error.
                await archive.SaveAccountAsync(metadata, response.RefreshToken, cancellationToken);
                verified = await api.GetMeAsync(response.AccessToken, cancellationToken);
                if (verified.Id != id)
                {
                    await archive.SaveAccountAsync(metadata, null, CancellationToken.None);
                    throw new SessionExpiredException();
                }
            }
            catch (IdentityApiException exception) when (IsAuthenticationRejected(exception))
            {
                await archive.SaveAccountAsync(metadata, null, CancellationToken.None);
                throw new SessionExpiredException();
            }
            if (beforeActivation is not null && !await beforeActivation()) throw new OperationCanceledException();
            await stateGate.WaitAsync(cancellationToken);
            try
            {
                EnsureGeneration(state.Generation);
                await archive.SaveAccountAsync(verified, response.RefreshToken, cancellationToken);
                await archive.SetActiveAccountAsync(id, cancellationToken);
                generation++;
                RevocationUnconfirmed = false;
                ephemeralSession = false;
                tokens = response;
                refreshToken = response.RefreshToken;
                Volatile.Write(ref account, verified);
            }
            finally { stateGate.Release(); }
            return verified;
        }, cancellationToken);
        Changed?.Invoke();
        return profile;
    }

    public async Task<AccountResponse?> RestoreAsync(CancellationToken cancellationToken = default)
    {
        if (store is IAccountArchive archive)
        {
            if (!await archive.CanCoordinateAsync(cancellationToken)) return null;
            var id = await archive.ReadActiveAccountAsync(cancellationToken);
            return id is null ? null : await SwitchAccountAsync(id.Value, cancellationToken);
        }
        long currentGeneration;
        await stateGate.WaitAsync(cancellationToken);
        try
        {
            currentGeneration = generation;
            refreshToken ??= await store.ReadAsync(cancellationToken);
            if (refreshToken is null) return null;
        }
        finally
        {
            stateGate.Release();
        }

        return await LoadProfileAsync(currentGeneration, cancellationToken);
    }

    public async Task<AccountResponse> GetProfileAsync(CancellationToken cancellationToken = default)
    {
        var state = await ReadStateAsync(cancellationToken);
        return await LoadProfileAsync(state.Generation, cancellationToken);
    }

    public async Task<T> ExecuteAuthorizedAsync<T>(Func<string, CancellationToken, Task<T>> operation,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(operation);
        var state = await ReadStateAsync(cancellationToken);
        T result;
        try
        {
            var currentTokens = await EnsureTokensAsync(state.Generation, null, cancellationToken);
            try
            {
                result = await operation(currentTokens.AccessToken, cancellationToken);
            }
            catch (IdentityApiException exception) when (exception.StatusCode == HttpStatusCode.Unauthorized)
            {
                currentTokens = await EnsureTokensAsync(state.Generation, currentTokens, cancellationToken);
                try
                {
                    result = await operation(currentTokens.AccessToken, cancellationToken);
                }
                catch (IdentityApiException retryException) when (retryException.StatusCode == HttpStatusCode.Unauthorized)
                {
                    await ClearAsync(state.Generation, CancellationToken.None);
                    throw new SessionExpiredException();
                }
            }
        }
        catch
        {
            if ((await ReadStateAsync(CancellationToken.None)).Generation != state.Generation)
                throw new SessionExpiredException();
            throw;
        }

        await stateGate.WaitAsync(cancellationToken);
        try
        {
            EnsureGeneration(state.Generation);
            return result;
        }
        finally
        {
            stateGate.Release();
        }
    }

    public async Task<IReadOnlyList<SavedAccount>> ListAccountsAsync(CancellationToken cancellationToken = default)
    {
        if (store is not IAccountArchive archive) return [];
        var accounts = await archive.ListAccountsAsync(cancellationToken);
        var result = new List<SavedAccount>();
        var coordinated = await archive.CanCoordinateAsync(cancellationToken);
        foreach (var item in accounts)
            result.Add(new SavedAccount(item, !coordinated || await archive.ReadAccountAsync(item.Id, cancellationToken) is null));
        return result;
    }
    public async Task<bool> RemoveAccountAsync(int id, CancellationToken cancellationToken = default)
    {
        if (store is not IAccountArchive archive) throw new NotSupportedException();
        var wasActive = Account?.Id == id;
        var ephemeralRevoked = true;
        if (wasActive && ephemeralSession) ephemeralRevoked = await SignOutAsync(cancellationToken);
        else if (wasActive) await ClearAsync(null, CancellationToken.None);
        async Task<bool> RemoveLockedAsync()
        {
            var saved = await archive.ReadAccountAsync(id, CancellationToken.None);
            await archive.RemoveAccountAsync(id, CancellationToken.None);
            if (await archive.ReadActiveAccountAsync(CancellationToken.None) == id)
                await archive.SetActiveAccountAsync(null, CancellationToken.None);
            if (saved is null) return true;
            try { await api.LogoutAsync(new RefreshRequest(saved), cancellationToken); return true; }
            catch (HttpRequestException) { return false; }
            catch (OperationCanceledException) { return false; }
        }
        var revoked = await archive.CanCoordinateAsync(CancellationToken.None)
            ? await archive.WithAccountLockAsync(id, RemoveLockedAsync, CancellationToken.None)
            : await RemoveLockedAsync();
        revoked = revoked && ephemeralRevoked;
        if (wasActive && !revoked) RevocationUnconfirmed = true;
        // ClearAsync notifies before the archive changes; consumers also need the completed list.
        Changed?.Invoke();
        return revoked;
    }

    public async Task<bool> SignOutAllAsync(CancellationToken cancellationToken = default)
    {
        if (store is not IAccountArchive archive) return await SignOutAsync(cancellationToken);
        var accounts = await archive.ListAccountsAsync(CancellationToken.None);
        var allRevoked = !ephemeralSession || await SignOutAsync(cancellationToken);
        foreach (var item in accounts)
            if (!await RemoveAccountAsync(item.Id, cancellationToken)) allRevoked = false;
        if (!allRevoked) RevocationUnconfirmed = true;
        Changed?.Invoke();
        return allRevoked;
    }

    public async Task<bool> SignOutAsync(CancellationToken cancellationToken = default)
    {
        if (store is IAccountArchive && !ephemeralSession && Account is { } current) return await RemoveAccountAsync(current.Id, cancellationToken);
        // Sair limpa a sessão local mesmo quando o pedido remoto é cancelado.
        var (_, previousRefresh) = await ClearAsync(null, CancellationToken.None, readSavedToken: true);
        if (previousRefresh is null) return false;
        try
        {
            await api.LogoutAsync(new RefreshRequest(previousRefresh), cancellationToken);
            return true;
        }
        catch (HttpRequestException)
        {
            return false;
        }
        catch (OperationCanceledException)
        {
            return false;
        }
    }

    private async Task<AccountResponse> LoadProfileAsync(long currentGeneration, CancellationToken cancellationToken)
    {
        var currentTokens = await EnsureTokensAsync(currentGeneration, null, cancellationToken);
        AccountResponse profile;
        try
        {
            profile = await api.GetMeAsync(currentTokens.AccessToken, cancellationToken);
        }
        catch (IdentityApiException exception) when (exception.StatusCode == HttpStatusCode.Unauthorized)
        {
            currentTokens = await EnsureTokensAsync(currentGeneration, currentTokens, cancellationToken);
            try
            {
                profile = await api.GetMeAsync(currentTokens.AccessToken, cancellationToken);
            }
            catch (IdentityApiException retryException) when (IsAuthenticationRejected(retryException))
            {
                await InvalidateCurrentAsync(currentGeneration);
                throw new SessionExpiredException();
            }
        }
        catch (IdentityApiException exception) when (IsAuthenticationRejected(exception))
        {
            await InvalidateCurrentAsync(currentGeneration);
            throw new SessionExpiredException();
        }

        await stateGate.WaitAsync(cancellationToken);
        try
        {
            EnsureGeneration(currentGeneration);
            Volatile.Write(ref account, profile);
        }
        finally
        {
            stateGate.Release();
        }
        Changed?.Invoke();
        return profile;
    }

    private async Task InvalidateCurrentAsync(long expectedGeneration)
    {
        var current = Account;
        var state = await ReadStateAsync(CancellationToken.None);
        if (state.Generation != expectedGeneration) return;
        await ClearAsync(expectedGeneration, CancellationToken.None);
        if (current is null || state.RefreshToken is null || store is not IAccountArchive archive || ephemeralSession) return;
        await archive.WithAccountLockAsync(current.Id, async () =>
        {
            var saved = await archive.ReadAccountAsync(current.Id, CancellationToken.None);
            if (saved == state.RefreshToken)
                await archive.SaveAccountAsync(current, null, CancellationToken.None);
            return true;
        }, CancellationToken.None);
    }
    private async Task<TokenResponse> EnsureTokensAsync(long currentGeneration, TokenResponse? rejectedTokens,
        CancellationToken cancellationToken)
    {
        await refreshGate.WaitAsync(cancellationToken);
        try
        {
            var state = await ReadStateAsync(cancellationToken);
            if (state.Generation != currentGeneration) throw new SessionExpiredException();
            if (state.Tokens is not null && state.Tokens.AccessTokenExpiresAt > timeProvider.GetUtcNow().UtcDateTime
                && !ReferenceEquals(state.Tokens, rejectedTokens))
                return state.Tokens;
            if (state.RefreshToken is null || (store is not IAccountArchive && state.Tokens is not null
                && state.Tokens.RefreshTokenExpiresAt <= timeProvider.GetUtcNow().UtcDateTime))
            {
                await ClearAsync(currentGeneration, CancellationToken.None);
                throw new SessionExpiredException();
            }

            if (store is IAccountArchive archive && !ephemeralSession && Account is { } currentAccount)
            {
                return await archive.WithAccountLockAsync(currentAccount.Id, async () =>
                {
                    var saved = await archive.ReadAccountAsync(currentAccount.Id, cancellationToken);
                    if (saved is null) { await ClearAsync(currentGeneration, CancellationToken.None); throw new SessionExpiredException(); }
                    TokenResponse rotated;
                    try { rotated = await api.RefreshAsync(new RefreshRequest(saved), cancellationToken); }
                    catch (IdentityApiException exception) when (IsAuthenticationRejected(exception))
                    {
                        await archive.SaveAccountAsync(currentAccount, null, CancellationToken.None);
                        await ClearAsync(currentGeneration, CancellationToken.None);
                        throw new SessionExpiredException();
                    }
                    await archive.SaveAccountAsync(currentAccount, rotated.RefreshToken, cancellationToken);
                    await stateGate.WaitAsync(cancellationToken);
                    try
                    {
                        EnsureGeneration(currentGeneration);
                        tokens = rotated;
                        refreshToken = rotated.RefreshToken;
                    }
                    finally { stateGate.Release(); }
                    return rotated;
                }, cancellationToken);
            }

            TokenResponse response;
            try
            {
                response = await api.RefreshAsync(new RefreshRequest(state.RefreshToken), cancellationToken);
            }
            catch (IdentityApiException exception) when (IsAuthenticationRejected(exception))
            {
                await ClearAsync(currentGeneration, CancellationToken.None);
                throw new SessionExpiredException();
            }
            if (ephemeralSession)
            {
                await stateGate.WaitAsync(cancellationToken);
                try { EnsureGeneration(currentGeneration); tokens = response; refreshToken = response.RefreshToken; }
                finally { stateGate.Release(); }
            }
            else await SaveTokensAsync(currentGeneration, response, cancellationToken);
            return response;
        }
        finally
        {
            refreshGate.Release();
        }
    }

    private async Task SaveTokensAsync(long currentGeneration, TokenResponse response, CancellationToken cancellationToken)
    {
        var cleared = false;
        await stateGate.WaitAsync(cancellationToken);
        try
        {
            EnsureGeneration(currentGeneration);
            try
            {
                await store.WriteAsync(response.RefreshToken, cancellationToken);
                tokens = response;
                refreshToken = response.RefreshToken;
            }
            catch
            {
                generation++;
                tokens = null;
                refreshToken = null;
                Volatile.Write(ref account, null);
                cleared = true;
                await store.WriteAsync(null, CancellationToken.None);
                throw;
            }
        }
        finally
        {
            stateGate.Release();
            if (cleared) Changed?.Invoke();
        }
    }

    private async Task<(long Generation, string? RefreshToken)> ClearAsync(long? expectedGeneration,
        CancellationToken cancellationToken, bool readSavedToken = false)
    {
        var cleared = false;
        await stateGate.WaitAsync(cancellationToken);
        try
        {
            if (expectedGeneration is not null && generation != expectedGeneration) return (generation, null);
            generation++;
            var previousRefresh = refreshToken;
            tokens = null;
            refreshToken = null;
            Volatile.Write(ref account, null);
            cleared = true;
            try
            {
                if (readSavedToken) previousRefresh ??= await store.ReadAsync(CancellationToken.None);
            }
            finally
            {
                if (store is not IAccountArchive) await store.WriteAsync(null, CancellationToken.None);
            }
            return (generation, previousRefresh);
        }
        finally
        {
            stateGate.Release();
            if (cleared) Changed?.Invoke();
        }
    }

    private async Task<(long Generation, TokenResponse? Tokens, string? RefreshToken)> ReadStateAsync(
        CancellationToken cancellationToken)
    {
        await stateGate.WaitAsync(cancellationToken);
        try
        {
            return (generation, tokens, refreshToken);
        }
        finally
        {
            stateGate.Release();
        }
    }

    private void EnsureGeneration(long currentGeneration)
    {
        if (generation != currentGeneration) throw new SessionExpiredException();
    }

    private static bool IsAuthenticationRejected(IdentityApiException exception)
        => exception.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden;
}

public sealed record SavedAccount(AccountResponse Account, bool NeedsSignIn);
