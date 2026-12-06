using System.Net;
using System.Net.Http.Json;
using System.Reflection;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using SchoolGether.ApiClient.Identity;
using SchoolGether.ApiClient.Support;
using SchoolGether.Contracts.Identity;
using SchoolGether.Contracts.Institutions;
using SchoolGether.Contracts.Support;
using SchoolGether.Web.Calendar;
using SchoolGether.Web.Identity;
using SchoolGether.Web.Institutions;
using SchoolGether.Web.Support;

namespace SchoolGether.Web.Tests;

public sealed class ExistingEditorAccountGuardTests
{
    [Theory]
    [InlineData(typeof(SchoolCalendar), "title", "Evento", "New")]
    [InlineData(typeof(SupportNewTicket), "subject", "Pedido", null)]
    [InlineData(typeof(SupportComposer), "text", "Mensagem", null)]
    [InlineData(typeof(SupportWorkspace), "newDraft", true, null)]
    [InlineData(typeof(SupportConversation), "status", "InProgress", null)]
    [InlineData(typeof(InstitutionSetupForm), "name", "Escola alterada", null)]
    [InlineData(typeof(InstitutionMemberForm), "name", "Novo aluno", null)]
    public async Task Existing_draft_requires_confirmation_and_disposal_unregisters_it(Type type, string field, object value, string? begin)
    {
        await using var fixture = new Fixture();
        var component = await fixture.Open(type);
        try
        {
            if (begin is not null) await Call(component, begin);
            Set(component, field, value);
            fixture.Js.Confirm = false;
            Assert.False(await fixture.Guard.CanChangeAsync());
            fixture.Js.Confirm = true;
            Assert.True(await fixture.Guard.CanChangeAsync());
        }
        finally { ((IDisposable)component).Dispose(); }
        fixture.Js.Confirm = false;
        Assert.True(await fixture.Guard.CanChangeAsync());
    }

    [Theory]
    [InlineData(typeof(SchoolCalendar), "busy")]
    [InlineData(typeof(SupportNewTicket), "Busy")]
    [InlineData(typeof(SupportComposer), "Busy")]
    [InlineData(typeof(SupportWorkspace), "detailBusy")]
    [InlineData(typeof(SupportConversation), "Busy")]
    [InlineData(typeof(InstitutionSetupForm), "Busy")]
    [InlineData(typeof(InstitutionMemberForm), "Busy")]
    public async Task Existing_editor_busy_state_blocks_even_when_discard_is_accepted(Type type, string busyField)
    {
        await using var fixture = new Fixture();
        using var component = (IDisposable)await fixture.Open(type);
        Set(component, busyField, true);
        Assert.False(await fixture.Guard.CanChangeAsync());
    }

    [Theory]
    [InlineData(typeof(SchoolCalendar), "New", "Save")]
    [InlineData(typeof(SupportNewTicket), null, "CreateAsync")]
    public async Task Uncertain_creation_blocks_switch_and_keeps_recovery_request(Type type, string? begin, string save)
    {
        await using var fixture = new Fixture();
        using var component = (IDisposable)await fixture.Open(type);
        if (begin is not null) await Call(component, begin);
        Set(component, type == typeof(SchoolCalendar) ? "title" : "subject", "Pedido incerto");
        if (type == typeof(SupportNewTicket)) Set(component, "description", "Descrição");
        fixture.LoseWriteResponse = true;
        await Call(component, save);
        var request = Get(component, type == typeof(SchoolCalendar) ? "pendingCreate" : "pending");
        Assert.NotNull(request);
        Assert.False(await fixture.Guard.CanChangeAsync());
        Assert.Same(request, Get(component, type == typeof(SchoolCalendar) ? "pendingCreate" : "pending"));
    }

    [Theory]
    [InlineData(typeof(SupportComposer))]
    [InlineData(typeof(SupportWorkspace))]
    public async Task Uncertain_support_message_blocks_switch_without_replacing_its_key(Type type)
    {
        await using var fixture = new Fixture();
        using var component = (IDisposable)await fixture.Open(type);
        await fixture.Conversation.LoadAsync(3);
        await fixture.Conversation.SetDraftAsync("Mensagem incerta");
        Assert.True(await fixture.Guard.CanChangeAsync());
        fixture.LoseWriteResponse = true;
        await Assert.ThrowsAsync<HttpRequestException>(() => fixture.Conversation.SendDraftAsync());
        var draft = fixture.Conversation.Draft;
        Assert.True(fixture.Conversation.DeliveryUncertain);
        Assert.False(await fixture.Guard.CanChangeAsync());
        Assert.Same(draft, fixture.Conversation.Draft);
    }

    internal static async Task Call(object component, string method)
    {
        if (component.GetType().GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(component, null) is Task task) await task;
    }
    internal static object? Get(object component, string name)
    {
        for (var type = component.GetType(); type is not null; type = type.BaseType)
        {
            if (type.GetField(name, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.DeclaredOnly) is { } field) return field.GetValue(component);
            if (type.GetProperty(name, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.DeclaredOnly) is { } property) return property.GetValue(component);
        }
        throw new InvalidOperationException(name);
    }
    internal static void Set(object component, string name, object value)
    {
        for (var type = component.GetType(); type is not null; type = type.BaseType)
        {
            if (type.GetField(name, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.DeclaredOnly) is { } field) { field.SetValue(component, value); return; }
            if (type.GetProperty(name, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.DeclaredOnly) is { } property) { property.SetValue(component, value); return; }
        }
        throw new InvalidOperationException(name);
    }

    private sealed class Fixture : HttpMessageHandler, IAsyncDisposable
    {
        private readonly ServiceProvider services;
        private readonly HttpClient offlineLiveHttp = new();
        public readonly TestJsRuntime Js = new();
        public bool LoseWriteResponse;
        public AccountChangeGuard Guard => services.GetRequiredService<AccountChangeGuard>();
        public SupportConversationState Conversation => services.GetRequiredService<SupportConversationState>();
        public Fixture()
        {
            var registrations = new ServiceCollection();
            registrations.AddSingleton<Microsoft.JSInterop.IJSRuntime>(Js);
            registrations.AddMemoryIdentitySession("https://example.test/", false);
            registrations.AddScoped(_ => new HttpClient(this, false) { BaseAddress = new Uri("https://example.test/") });
            // No live endpoint: state recovery is exercised entirely through the controlled HTTP handler.
            registrations.AddScoped(provider => new SupportLiveClient(offlineLiveHttp, provider.GetRequiredService<IdentitySession>()));
            services = registrations.BuildServiceProvider();
        }
        public async Task<object> Open(Type type)
        {
            await services.GetRequiredService<IdentitySession>().SignInAsync(new("admin@example.test", "test-password"));
            var component = Activator.CreateInstance(type)!;
            foreach (var owner in Hierarchy(type))
                foreach (var property in owner.GetProperties(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
                    if (property.GetCustomAttribute<InjectAttribute>() is not null) property.SetValue(component, services.GetRequiredService(property.PropertyType));
            if (component is InstitutionSetupForm setup)
            {
                typeof(InstitutionSetupForm).GetProperty("Value")!.SetValue(setup, new InstitutionSetupResponse(2, "Escola", "School", null, "2026/2027", true, 1, "2026/2027"));
                await Call(component, "OnParametersSet");
            }
            if (component is SupportComposer composer) typeof(SupportComposer).GetProperty("State")!.SetValue(composer, services.GetRequiredService<SchoolGether.ApiClient.Support.SupportConversationState>());
            if (component is SupportConversation)
                typeof(SupportConversationState).GetProperty("Ticket")!.SetValue(Conversation, new SupportTicketResponse(3, 2, 7, "Administrador", "Pedido", "Technical", "Normal", "Open", null, null, 1, DateTime.UtcNow, null, null, null, true, true, true));
            await Call(component, "OnInitialized");
            await Call(component, "OnInitializedAsync");
            return component;
        }
        private static IEnumerable<Type> Hierarchy(Type type) { for (var current = type; current is not null; current = current.BaseType) yield return current; }
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            var path = request.RequestUri!.AbsolutePath;
            var account = new AccountResponse(7, "admin@example.test", "Administrador", "InstitutionAdmin", 2);
            if (path.EndsWith("/login")) return Task.FromResult(Json(new TokenResponse("test-token", DateTime.UtcNow.AddHours(1), new string('a', 64), DateTime.UtcNow.AddDays(1), account)));
            if (path.EndsWith("/me")) return Task.FromResult(Json(account));
            if (request.Method != HttpMethod.Get && LoseWriteResponse) throw new HttpRequestException("Response lost after commit");
            if (path.EndsWith("/context")) return Task.FromResult(Json(new { enabled = false, canOpen = true, canReadGlobal = false, canManageGlobal = false }));
            if (path.Contains("/messages")) return Task.FromResult(Json(new SupportMessagePageResponse([], false)));
            if (path.EndsWith("/tickets/3")) return Task.FromResult(Json(new SupportTicketResponse(3, 2, 7, "Administrador", "Pedido", "Technical", "Normal", "Open", null, null, 1, DateTime.UtcNow, null, null, null, true, false, false)));
            return Task.FromResult(Json(new { items = Array.Empty<object>(), total = 0, page = 1, pageSize = 30 }));
        }
        private static HttpResponseMessage Json<T>(T body) => new(HttpStatusCode.OK) { Content = JsonContent.Create(body) };
        public async ValueTask DisposeAsync() { await services.DisposeAsync(); offlineLiveHttp.Dispose(); Dispose(); }
    }
}
