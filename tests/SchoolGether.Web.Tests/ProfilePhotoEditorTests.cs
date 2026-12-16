using System.Net;
using System.Net.Http.Json;
using System.Reflection;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.JSInterop;
using SchoolGether.ApiClient.Identity;
using SchoolGether.Contracts.Identity;
using SchoolGether.Web.Identity;

namespace SchoolGether.Web.Tests;

public sealed class ProfilePhotoEditorTests
{
    [Fact]
    public async Task Selection_is_a_guarded_draft_and_account_change_discards_it_without_upload()
    {
        using var server = new Handler(); var js = new Js();
        using var services = Services(server, js);
        var session = services.GetRequiredService<IdentitySession>();
        await session.SignInAsync(new("one@example.test", "password"));
        await using var renderer = new HtmlRenderer(services, services.GetRequiredService<ILoggerFactory>());
        await renderer.Dispatcher.InvokeAsync(async () =>
        {
            var rendered = await renderer.RenderComponentAsync<Harness>();
            await Invoke(Harness.Instance!, "ChooseAsync", new InputFileChangeEventArgs([new File()]));
            var html = rendered.ToHtmlString();
            Assert.Contains("profile-photo-crop-preview", html);
            Assert.Contains("Mostrar fotografia inteira", html);
            Assert.Contains("type=\"range\"", html);
            Assert.Equal(0, server.Uploads);
            Assert.False(await services.GetRequiredService<AccountChangeGuard>().CanChangeAsync());
            Assert.Equal(1, js.Confirms);
            await session.SignInAsync(new("two@example.test", "password"));
            Assert.DoesNotContain("profile-photo-crop-preview", rendered.ToHtmlString());
            Assert.True(await services.GetRequiredService<AccountChangeGuard>().CanChangeAsync());
            await Invoke(Harness.Instance!, "SaveAsync");
            Assert.Equal(0, server.Uploads);
        });
    }

    [Fact]
    public async Task Only_explicit_save_after_preview_load_uploads_and_cancel_keeps_saved_photo()
    {
        using var server = new Handler(); using var services = Services(server, new Js());
        await services.GetRequiredService<IdentitySession>().SignInAsync(new("one@example.test", "password"));
        await using var renderer = new HtmlRenderer(services, services.GetRequiredService<ILoggerFactory>());
        await renderer.Dispatcher.InvokeAsync(async () =>
        {
            var rendered = await renderer.RenderComponentAsync<Harness>(); var editor = Harness.Instance!;
            await Invoke(editor, "ChooseAsync", new InputFileChangeEventArgs([new File()]));
            await Invoke(editor, "SaveAsync"); Assert.Equal(0, server.Uploads);
            await Invoke(editor, "PreviewLoaded"); await Invoke(editor, "SaveAsync");
            Assert.Equal(1, server.Uploads); Assert.Contains("mode=crop&zoom=1&x=0.5&y=0.5", server.Query);
            await Invoke(editor, "ChooseAsync", new InputFileChangeEventArgs([new File()]));
            await Invoke(editor, "CancelDraft");
            Assert.DoesNotContain("profile-photo-crop-preview", rendered.ToHtmlString()); Assert.Equal(1, server.Uploads);
        });
    }

    private static async Task Invoke(ProfilePhotoEditor editor, string name, params object[] args)
    {
        var result = typeof(ProfilePhotoEditor).GetMethod(name, BindingFlags.NonPublic | BindingFlags.Instance)!.Invoke(editor, args);
        if (result is Task task) await task;
        typeof(ComponentBase).GetMethod("StateHasChanged", BindingFlags.NonPublic | BindingFlags.Instance)!.Invoke(editor, null);
    }
    public sealed class Harness : ProfilePhotoEditor
    {
        public static Harness? Instance;
        protected override async Task OnInitializedAsync() { Instance = this; await base.OnInitializedAsync(); }
    }
    private static ServiceProvider Services(Handler server, Js js)
    {
        var services = new ServiceCollection(); services.AddLogging(); services.AddMemoryIdentitySession("https://example.test/", false);
        services.AddScoped(_ => new HttpClient(server) { BaseAddress = new("https://example.test/") });
        services.AddSingleton<IJSRuntime>(js); return services.BuildServiceProvider();
    }
    private sealed class Js : IJSRuntime
    {
        public int Confirms;
        public ValueTask<T> InvokeAsync<T>(string id, object?[]? args) { if (id == "confirm") Confirms++; return ValueTask.FromResult(default(T)!); }
        public ValueTask<T> InvokeAsync<T>(string id, CancellationToken ct, object?[]? args) => InvokeAsync<T>(id, args);
    }
    private sealed class File : IBrowserFile
    {
        public string Name => "photo.png";
        public DateTimeOffset LastModified => DateTimeOffset.UtcNow;
        public long Size => 4;
        public string ContentType => "image/png";
        public Stream OpenReadStream(long maxAllowedSize = 512000, CancellationToken cancellationToken = default) => new MemoryStream([137,80,78,71]);
    }
    private sealed class Handler : HttpMessageHandler
    {
        public int Uploads;
        public string? Query;
        private AccountResponse? account;
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            if (request.RequestUri!.AbsolutePath.EndsWith("/photo"))
            {
                if (request.Method == HttpMethod.Put) { Uploads++; Query = request.RequestUri.Query; return new(HttpStatusCode.NoContent); }
                return new(HttpStatusCode.NotFound);
            }
            if (request.RequestUri.AbsolutePath.EndsWith("/me")) return new(HttpStatusCode.OK) { Content = JsonContent.Create(account) };
            var login = (await request.Content!.ReadFromJsonAsync<LoginRequest>(ct))!;
            account = new AccountResponse(login.Email.StartsWith("one") ? 1 : 2, login.Email, "Pessoa", "Student", 3);
            return new(HttpStatusCode.OK) { Content = JsonContent.Create(new TokenResponse("access", DateTime.UtcNow.AddMinutes(5), new string('a',64), DateTime.UtcNow.AddDays(1), account)) };
        }
    }
}

