using Microsoft.JSInterop;
using SchoolGether.ApiClient.Identity;
using SchoolGether.Contracts.Identity;

namespace SchoolGether.Web.Identity;

public sealed class BrowserAccountArchive(IJSRuntime js, HttpClient http) : IAccountArchive
{
    private DotNetObjectReference<BrowserAccountArchive>? subscription;
    public event Action<int>? AccountRemoved;
    public async Task<bool> CanCoordinateAsync(CancellationToken ct) => await js.InvokeAsync<bool>("schoolAccounts.canCoordinate", ct);
    [JSInvokable] public void AccountChanged(string api, int id, bool removed) { if (removed && api == Origin) AccountRemoved?.Invoke(id); }
    private async Task EnsureSubscribedAsync(CancellationToken ct)
    {
        if (subscription is not null) return;
        subscription = DotNetObjectReference.Create(this);
        await js.InvokeVoidAsync("schoolAccounts.subscribe", ct, subscription);
    }
    private string Origin => http.BaseAddress?.AbsoluteUri ?? throw new InvalidOperationException("API not configured");
    private sealed record Entry(AccountResponse Account, string? Token);
    public async Task<IReadOnlyList<AccountResponse>> ListAccountsAsync(CancellationToken ct)
        => (await js.InvokeAsync<Entry[]>("schoolAccounts.list", ct, Origin)).Select(entry => entry.Account).ToArray();
    public async Task<string?> ReadAccountAsync(int id, CancellationToken ct)
        => (await js.InvokeAsync<Entry?>("schoolAccounts.get", ct, Origin, id))?.Token;
    public async Task SaveAccountAsync(AccountResponse account, string? token, CancellationToken ct)
        => await js.InvokeVoidAsync("schoolAccounts.put", ct, Origin, account, token);
    public async Task RemoveAccountAsync(int id, CancellationToken ct)
        => await js.InvokeVoidAsync("schoolAccounts.remove", ct, Origin, id);
    public async Task<int?> ReadActiveAccountAsync(CancellationToken ct) { await EnsureSubscribedAsync(ct); return await js.InvokeAsync<int?>("schoolAccounts.active", ct, Origin); }
    public async Task SetActiveAccountAsync(int? id, CancellationToken ct)
        => await js.InvokeVoidAsync("schoolAccounts.setActive", ct, Origin, id);
    public async Task<string?> ReadAsync(CancellationToken ct)
        => await ReadActiveAccountAsync(ct) is int id ? await ReadAccountAsync(id, ct) : null;
    public async Task WriteAsync(string? token, CancellationToken ct)
    {
        var id = await ReadActiveAccountAsync(ct);
        if (id is null) return;
        var account = (await ListAccountsAsync(ct)).FirstOrDefault(item => item.Id == id);
        if (account is not null) await SaveAccountAsync(account, token, ct);
    }
    public async Task<T> WithAccountLockAsync<T>(int id, Func<Task<T>> action, CancellationToken ct)
    {
        await EnsureSubscribedAsync(ct);
        var callback = new LockCallback<T>(action);
        using var reference = DotNetObjectReference.Create(callback);
        await js.InvokeVoidAsync("schoolAccounts.withDotNetLock", ct, Origin, id, reference);
        return callback.Result();
    }
    public sealed class LockCallback<T>(Func<Task<T>> action)
    {
        private T? result;
        private Exception? error;
        [JSInvokable] public async Task Run()
        {
            try { result = await action(); }
            catch (Exception exception) { error = exception; }
        }
        public T Result()
        {
            if (error is not null) System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(error).Throw();
            return result!;
        }
    }
}
