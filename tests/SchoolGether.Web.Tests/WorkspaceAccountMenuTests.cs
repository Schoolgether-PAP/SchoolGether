using System.Net;
using System.Net.Http.Json;
using System.Reflection;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.RenderTree;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.JSInterop;
using SchoolGether.ApiClient.Identity;
using SchoolGether.Contracts.Identity;
using SchoolGether.Web.Identity;
using SchoolGether.Web.Layout;
using SchoolGether.Web.Learning;

#pragma warning disable BL0006 // Exercise actual input and submit events without a browser dependency.

namespace SchoolGether.Web.Tests;

public sealed class WorkspaceAccountMenuTests
{
    [Theory]
    [InlineData("profileOpen", "profileToggle")]
    [InlineData("settingsOpen", "settingsToggle")]
    public async Task Escape_closes_popover_and_restores_its_trigger(string state, string trigger)
    {
        var services = new ServiceCollection();
        services.AddMemoryIdentitySession("https://example.test/", false);
        var js = new Js(); services.AddSingleton<IJSRuntime>(js);
        services.AddScoped(typeof(PendingLearningCreation<>)); services.AddScoped<AccountChangeGuard>();
        using var provider = services.BuildServiceProvider();
        await using var renderer = new MenuRenderer(provider);
        var menu = new WorkspaceAccountMenu();
        foreach (var property in typeof(WorkspaceAccountMenu).GetProperties(BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public))
            if (property.GetCustomAttribute<InjectAttribute>() is not null)
                property.SetValue(menu, provider.GetRequiredService(property.PropertyType));
        Set(menu, state, true);
        await renderer.Dispatcher.InvokeAsync(async () =>
        {
            await renderer.Open(menu);
            Set(menu, trigger, new ElementReference(trigger, new WebElementReferenceContext(js)));
            await renderer.Escape();
        });
        Assert.False((bool)typeof(WorkspaceAccountMenu).GetField(state, BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(menu)!);
        Assert.Equal("Blazor._internal.domWrapper.focus", js.LastCall);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Add_account_uses_current_input_before_blur_and_clears_password(bool reject)
    {
        using var handler = new LoginHandler { Reject = reject };
        var services = new ServiceCollection();
        services.AddMemoryIdentitySession("https://example.test/", false);
        services.AddScoped(_ => new HttpClient(handler, false) { BaseAddress = new("https://example.test/") });
        services.AddSingleton<IJSRuntime>(new Js());
        services.AddScoped(typeof(PendingLearningCreation<>));
        services.AddScoped<AccountChangeGuard>();
        using var provider = services.BuildServiceProvider();
        await using var renderer = new MenuRenderer(provider);
        var menu = new WorkspaceAccountMenu();
        foreach (var property in typeof(WorkspaceAccountMenu).GetProperties(BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public))
            if (property.GetCustomAttribute<InjectAttribute>() is not null)
                property.SetValue(menu, provider.GetRequiredService(property.PropertyType));
        Set(menu, "profileOpen", true);
        Set(menu, "adding", true);
        await renderer.Dispatcher.InvokeAsync(async () =>
        {
            await renderer.Open(menu);
            await renderer.Input(0, "student@example.test");
            await renderer.Input(1, "test-password");
            await renderer.Submit();
        });

        Assert.Equal(new LoginRequest("student@example.test", "test-password"), handler.LastLogin);
        Assert.Equal("", typeof(WorkspaceAccountMenu).GetField("password", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(menu));
        Assert.Equal(!reject, provider.GetRequiredService<IdentitySession>().Account is not null);
    }

    private static void Set(object target, string name, object value)
        => target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(target, value);

    private sealed class MenuRenderer(IServiceProvider services) : Renderer(services, NullLoggerFactory.Instance)
    {
        private int root;
        public override Dispatcher Dispatcher { get; } = Dispatcher.CreateDefault();
        public Task Open(IComponent component) => RenderRootComponentAsync(root = AssignRootComponentId(component));
        public Task Input(int index, string value) => DispatchEventAsync(Event("oninput", index), null, new ChangeEventArgs { Value = value });
        public Task Submit() => DispatchEventAsync(Event("onsubmit", 0), null, EventArgs.Empty);
        public Task Escape() => DispatchEventAsync(Event("onkeydown", 0), null, new KeyboardEventArgs { Key = "Escape" });
        private ulong Event(string name, int index)
        {
            var frames = GetCurrentRenderTreeFrames(root);
            var matches = frames.Array.Take(frames.Count).Where(frame => frame.FrameType == RenderTreeFrameType.Attribute && frame.AttributeName == name).ToArray();
            Assert.True(matches.Length > index, $"Missing {name} handler {index}; input must be available before blur.");
            return matches[index].AttributeEventHandlerId;
        }
        protected override Task UpdateDisplayAsync(in RenderBatch renderBatch) => Task.CompletedTask;
        protected override void HandleException(Exception exception) => throw exception;
    }

    private sealed class LoginHandler : HttpMessageHandler
    {
        public bool Reject;
        public LoginRequest? LastLogin;
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            var account = new AccountResponse(7, "student@example.test", "Aluno", "Student", 2);
            if (request.RequestUri!.AbsolutePath.EndsWith("/login"))
            {
                LastLogin = await request.Content!.ReadFromJsonAsync<LoginRequest>(ct);
                if (Reject) return new(HttpStatusCode.Unauthorized);
                return Json(new TokenResponse("access", DateTime.UtcNow.AddMinutes(5), new string('a', 64), DateTime.UtcNow.AddDays(1), account));
            }
            return Json(account);
        }
        private static HttpResponseMessage Json<T>(T body) => new(HttpStatusCode.OK) { Content = JsonContent.Create(body) };
    }
    private sealed class Js : IJSRuntime
    {
        public string? LastCall;
        public ValueTask<T> InvokeAsync<T>(string id, object?[]? args)
        {
            LastCall = id;
            return ValueTask.FromResult(id == "saguiPreferences.get" ? (T)Activator.CreateInstance(typeof(T))! : default(T)!);
        }
        public ValueTask<T> InvokeAsync<T>(string id, CancellationToken ct, object?[]? args) => InvokeAsync<T>(id, args);
    }
}
