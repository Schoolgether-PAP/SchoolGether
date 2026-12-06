using SchoolGether.Contracts.Identity;

namespace SchoolGether.ApiClient.Identity;

// The lock covers reading, rotating and replacing one account's refresh token across tabs.
public interface IAccountArchive : IRefreshTokenStore
{
    event Action<int>? AccountRemoved;
    Task<bool> CanCoordinateAsync(CancellationToken cancellationToken);
    Task<IReadOnlyList<AccountResponse>> ListAccountsAsync(CancellationToken cancellationToken);
    Task<string?> ReadAccountAsync(int accountId, CancellationToken cancellationToken);
    Task SaveAccountAsync(AccountResponse account, string? refreshToken, CancellationToken cancellationToken);
    Task RemoveAccountAsync(int accountId, CancellationToken cancellationToken);
    Task<int?> ReadActiveAccountAsync(CancellationToken cancellationToken);
    Task SetActiveAccountAsync(int? accountId, CancellationToken cancellationToken);
    Task<T> WithAccountLockAsync<T>(int accountId, Func<Task<T>> action, CancellationToken cancellationToken);
}
