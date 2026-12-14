using System.Net;
using System.Net.Http.Json;
using System.Reflection;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.RenderTree;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using SchoolGether.ApiClient.Identity;
using SchoolGether.Contracts.Identity;
using SchoolGether.Web.Identity;

#pragma warning disable BL0006 // Minimal renderer exercises the page's actual lifecycle without a new test dependency.

namespace SchoolGether.Web.Tests;

public sealed class IdentityPageAccountTests
{
    [Fact]
    public void Reauthentication_selection_during_login_cannot_replace_the_credentials_being_sent()
    {
        using var http = new HttpClient();
        var session = new IdentitySession(new IdentityApiClient(http), new MemoryRefreshTokenStore(), TimeProvider.System);
        using var page = new IdentityPage();
        var type = typeof(IdentityPage);
        type.GetProperty("Session", BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(page, session);
        void Set(string name, object value) => type.GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(page, value);
        object? Get(string name) => type.GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(page);
        Set("busy", true); Set("email", "sending@example.test"); Set("password", "test-password");
        type.GetMethod("Reenter", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(page, ["other@example.test"]);
        Assert.Equal("sending@example.test", Get("email")); Assert.Equal("test-password", Get("password"));
    }
    [Fact]
    public async Task Menu_account_removal_refreshes_login_list_after_archive_finishes()
    {
        using var http = new HttpClient(new Handler()) { BaseAddress = new Uri("https://example.test/") };
        var archive = new Archive();
        var session = new IdentitySession(new IdentityApiClient(http), archive, TimeProvider.System);
        using var services = new ServiceCollection().BuildServiceProvider();
        await using var renderer = new TestRenderer(services);
        var page = new LoginStatePage();
        typeof(IdentityPage).GetProperty("Session", BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(page, session);
        await renderer.Dispatcher.InvokeAsync(() => renderer.Open(page));
        await renderer.Dispatcher.InvokeAsync(async () =>
        {
            await session.AddAccountAsync(new("a@example.test", "test-password"));
            await session.AddAccountAsync(new("b@example.test", "test-password"));
            await session.RemoveAccountAsync(8); // Same direct session path as the profile menu.
        });
        Assert.Equal(new[] { 7 }, Accounts(page).Select(item => item.Account.Id));

        await renderer.Dispatcher.InvokeAsync(() => session.SignOutAllAsync());
        Assert.Empty(Accounts(page));
    }

    private static IReadOnlyList<SavedAccount> Accounts(IdentityPage page)
        => (IReadOnlyList<SavedAccount>)typeof(IdentityPage).GetField("savedAccounts", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(page)!;
    // Keep the real page lifecycle/event handler and omit unrelated workspace rendering.
    private sealed class LoginStatePage : IdentityPage
    {
        protected override void BuildRenderTree(RenderTreeBuilder builder) { }
        protected override Task OnAfterRenderAsync(bool firstRender) => Task.CompletedTask;
    }
    private sealed class TestRenderer(IServiceProvider services) : Renderer(services, NullLoggerFactory.Instance)
    {
        public override Dispatcher Dispatcher { get; } = Dispatcher.CreateDefault();
        public Task Open(IComponent component) => RenderRootComponentAsync(AssignRootComponentId(component));
        protected override Task UpdateDisplayAsync(in RenderBatch renderBatch) => Task.CompletedTask;
        protected override void HandleException(Exception exception) => throw exception;
    }
    private sealed class Handler : HttpMessageHandler
    {
        private int id = 7;
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            if (request.RequestUri!.AbsolutePath.EndsWith("/logout")) return new(HttpStatusCode.NoContent);
            if (request.RequestUri.AbsolutePath.EndsWith("/login"))
            {
                var login = await request.Content!.ReadFromJsonAsync<LoginRequest>(ct);
                id = login!.Email == "a@example.test" ? 7 : 8;
                return Json(new TokenResponse("access", DateTime.UtcNow.AddMinutes(5), new string((char)('a' + id), 64), DateTime.UtcNow.AddDays(1), Profile()));
            }
            return Json(Profile());
        }
        private AccountResponse Profile() => new(id, id == 7 ? "a@example.test" : "b@example.test", "Conta " + id, "Student", 2);
        private static HttpResponseMessage Json<T>(T body) => new(HttpStatusCode.OK) { Content = JsonContent.Create(body) };
    }
    private sealed class Archive : IAccountArchive
    {
        public event Action<int>? AccountRemoved { add { } remove { } }
        private readonly Dictionary<int, (AccountResponse Account, string? Token)> accounts = [];
        private int? active;
        public Task<bool> CanCoordinateAsync(CancellationToken ct) => Task.FromResult(true);
        public Task<IReadOnlyList<AccountResponse>> ListAccountsAsync(CancellationToken ct) => Task.FromResult<IReadOnlyList<AccountResponse>>(accounts.Values.Select(item => item.Account).ToArray());
        public Task<string?> ReadAccountAsync(int id, CancellationToken ct) => Task.FromResult(accounts.TryGetValue(id, out var item) ? item.Token : null);
        public Task SaveAccountAsync(AccountResponse account, string? token, CancellationToken ct) { accounts[account.Id] = (account, token); return Task.CompletedTask; }
        public Task RemoveAccountAsync(int id, CancellationToken ct) { accounts.Remove(id); return Task.CompletedTask; }
        public Task<int?> ReadActiveAccountAsync(CancellationToken ct) => Task.FromResult(active);
        public Task SetActiveAccountAsync(int? id, CancellationToken ct) { active = id; return Task.CompletedTask; }
        public Task<T> WithAccountLockAsync<T>(int id, Func<Task<T>> action, CancellationToken ct) => action();
        public Task<string?> ReadAsync(CancellationToken ct) => active is int id ? ReadAccountAsync(id, ct) : Task.FromResult<string?>(null);
        public Task WriteAsync(string? token, CancellationToken ct) => Task.CompletedTask;
    }
}
