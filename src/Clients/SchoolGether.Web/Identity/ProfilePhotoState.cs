using SchoolGether.ApiClient.Identity;
using SchoolGether.Contracts.Identity;

namespace SchoolGether.Web.Identity;

// Only the active account's authenticated bytes are held in memory. Never cache photos in localStorage.
public sealed class ProfilePhotoState : IDisposable
{
    private readonly IdentitySession session;
    private readonly ProfilePhotoApiClient api;
    private (int? Id, long Generation) account;
    private long revision;
    private bool loaded;
    private Task? loading;
    public string? Source { get; private set; }
    public event Action? Changed;
    public ProfilePhotoState(IdentitySession session, ProfilePhotoApiClient api)
    { this.session = session; this.api = api; account = (session.Account?.Id, session.Generation); session.Changed += SessionChanged; }
    private void SessionChanged()
    {
        var next = (session.Account?.Id, session.Generation);
        if (next == account) return;
        account = next; revision++; Source = null; loaded = false; loading = null; Changed?.Invoke();
    }
    public Task LoadAsync(bool force = false)
    {
        SessionChanged();
        if (account.Id is null) return Task.CompletedTask;
        if (!force && (loaded || loading is not null)) return loading ?? Task.CompletedTask;
        loaded = false;
        var task = FetchAsync(++revision);
        // HTTP test handlers and cached responses may finish synchronously, including failures.
        loading = task.IsCompleted ? null : task;
        return task;
    }
    private async Task FetchAsync(long request)
    {
        try
        {
            var photo = await api.GetAsync();
            if (request != revision) return;
            Source = photo is null ? null : $"data:{photo.ContentType};base64,{Convert.ToBase64String(photo.Bytes)}";
            loaded = true; Changed?.Invoke();
        }
        finally { if (request == revision) loading = null; }
    }
    public async Task UploadAsync(byte[] bytes)
        => await UploadAsync(bytes, new());
    public async Task UploadAsync(byte[] bytes, ProfilePhotoResize resize)
    {
        var current = account;
        await api.PutAsync(bytes, resize);
        if (current == account) await LoadAsync(force: true);
    }
    public async Task DeleteAsync()
    {
        var current = account;
        await api.DeleteAsync();
        if (current != account) return;
        revision++; loading = null; Source = null; loaded = true; Changed?.Invoke();
    }
    public void Dispose() => session.Changed -= SessionChanged;
}
