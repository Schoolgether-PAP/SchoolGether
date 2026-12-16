using System.Net;
using System.Net.Http.Json;
using System.Reflection;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.JSInterop;
using SchoolGether.ApiClient.Identity;
using SchoolGether.Contracts.Identity;
using SchoolGether.Contracts.Platform;
using SchoolGether.Contracts.Institutions;
using SchoolGether.Contracts.Billing;
using SchoolGether.Web.Identity;
using SchoolGether.Web.Platform;
using SchoolGether.Web.Institutions;

namespace SchoolGether.Web.Tests;

public sealed class ProfileShellTests
{
    [Theory]
    [InlineData("PlatformAdmin")]
    [InlineData("InstitutionAdmin")]
    [InlineData("Teacher")]
    [InlineData("Student")]
    public async Task Each_profile_has_photo_controls_and_its_account_menu_in_the_sidebar(string role)
    {
        var account = new AccountResponse(7, "person@example.test", "Pessoa Exemplo", role, role == "PlatformAdmin" ? null : 2);
        var services = new ServiceCollection(); services.AddLogging();
        services.AddMemoryIdentitySession("https://example.test/", false);
        services.AddScoped(_ => new HttpClient(new Handler(account)) { BaseAddress = new("https://example.test/") });
        services.AddSingleton<IJSRuntime>(new Js());
        services.AddSingleton<NavigationManager>(new Navigation());
        using var provider = services.BuildServiceProvider();
        await provider.GetRequiredService<IdentitySession>().SignInAsync(new(account.Email, "password"));
        await using var renderer = new HtmlRenderer(provider, provider.GetRequiredService<ILoggerFactory>());
        var type = role switch { "PlatformAdmin" => typeof(PlatformProfile), "InstitutionAdmin" => typeof(InstitutionProfile), _ => typeof(MemberProfile) };
        var parameters = role is "Teacher" or "Student" ? ParameterView.FromDictionary(new Dictionary<string, object?> { ["Account"] = account }) : ParameterView.Empty;
        var html = await renderer.Dispatcher.InvokeAsync(async () => (await renderer.RenderComponentAsync(type, parameters)).ToHtmlString());
        Assert.Contains("type=\"file\"", html);
        Assert.Contains("image/png,image/jpeg,image/webp", html);
        Assert.Contains(account.Name, html); Assert.Contains(account.Email, html);
        var asideStart = html.IndexOf("<aside", StringComparison.Ordinal);
        var asideEnd = html.IndexOf("</aside>", asideStart, StringComparison.Ordinal);
        var accountMenu = html.IndexOf("class=\"account-actions\"", StringComparison.Ordinal);
        Assert.True(accountMenu > asideStart && accountMenu < asideEnd, "Account/profile and settings controls must be in the sidebar.");
        Assert.DoesNotContain("workspace-saved", html);
    }
    private static void Field<T>(object instance, string name, object value) => typeof(T).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(instance, value);
    private sealed class PlatformProfile : PlatformPanel
    {
        protected override Task OnInitializedAsync()
        {
            Field<PlatformPanel>(this, "area", "PlatformProfile");
            var context = new PlatformContextResponse(7, true, [], 1);
            Field<PlatformPanel>(this, "context", context); Context = context;
            return Task.CompletedTask;
        }
    }
    private sealed class InstitutionProfile : InstitutionPanel
    {
        protected override Task OnInitializedAsync()
        {
            Field<InstitutionPanel>(this, "area", "InstitutionProfile");
            Field<InstitutionPanel>(this, "setup", new InstitutionSetupResponse(2, "Escola", "School", null, "2026/2027", true, 1, "2026/2027"));
            Field<InstitutionPanel>(this, "subscription", new InstitutionSubscriptionResponse("None", null, null, 0));
            return Task.CompletedTask;
        }
    }
    private sealed class MemberProfile : MemberWorkspace
    {
        protected override void OnInitialized() => Field<MemberWorkspace>(this, "section", "profile");
    }
    private sealed class Handler(AccountResponse account) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            if (request.RequestUri!.AbsolutePath.EndsWith("/photo")) return Task.FromResult(new HttpResponseMessage(HttpStatusCode.NotFound));
            object body = request.RequestUri.AbsolutePath.EndsWith("/login")
                ? new TokenResponse("access", DateTime.UtcNow.AddMinutes(5), new string('a',64), DateTime.UtcNow.AddDays(1), account) : account;
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = JsonContent.Create(body) });
        }
    }
    private sealed class Js : IJSRuntime
    {
        public ValueTask<T> InvokeAsync<T>(string id, object?[]? args) => ValueTask.FromResult(default(T)!);
        public ValueTask<T> InvokeAsync<T>(string id, CancellationToken ct, object?[]? args) => InvokeAsync<T>(id, args);
    }
    private sealed class Navigation : NavigationManager
    {
        public Navigation() => Initialize("https://example.test/", "https://example.test/");
        protected override void NavigateToCore(string uri, bool forceLoad) { }
    }
}
