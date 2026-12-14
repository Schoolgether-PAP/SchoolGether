using System.Net;
using System.Net.Http.Json;
using System.Reflection;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.RenderTree;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using SchoolGether.ApiClient.Identity;
using SchoolGether.Contracts.Calendar;
using SchoolGether.Contracts.Identity;
using SchoolGether.Web.Calendar;
using SchoolGether.Web.Identity;
using SchoolGether.Web.Layout;
using SchoolGether.Web.Institutions;
using SchoolGether.Contracts.Institutions;
using SchoolGether.Contracts.Billing;

namespace SchoolGether.Web.Tests;

#pragma warning disable BL0006 // Real lifecycle without rendering unrelated child controls.

public sealed class CalendarWorkspaceTests
{
    [Fact]
    public async Task Activity_event_target_opens_authorized_detail_in_its_own_calendar_interval()
    {
        await using var f = new Fixture();
        using var c = await f.Open(initialEvent: 3);
        Assert.Equal(1, f.DetailReads); Assert.Equal(f.Event, Get(c, "viewed"));
        Assert.Equal(new DateTime(2026, 12, 11), Get(c, "day"));
    }
    [Theory]
    [InlineData("Teacher")]
    [InlineData("InstitutionAdmin")]
    public async Task Real_calendar_renders_both_filters_and_grid_after_load_and_filter_revision(string role)
    {
        await using var f = new Fixture(); f.Role = role; f.DelayRangeOnce = true;
        await using var renderer = new StateRenderer(f.Services);
        var opening = f.Rendered(renderer, realMarkup: true);
        await f.RangeStarted.Task.WaitAsync(TimeSpan.FromSeconds(5));
        await renderer.Dispatcher.InvokeAsync(() =>
        {
            Assert.Contains(renderer.Components<WorkspaceFilter>(), filter => filter.Options.Any(option => option.Value == "Pending") && filter.Options.Any(option => option.Value == "Published"));
            Assert.Equal(0, renderer.ElementsWithClass("calendar-day "));
        });
        f.ReleaseRange.SetResult();
        var c = await opening;
        Assert.False((bool)Get(c, "busy")!);
        Assert.True((bool)Get(c, "hasRange")!);
        Assert.Contains(renderer.Components<WorkspaceFilter>(), filter => filter.Options.Any(option => option.Value == "Pending") && filter.Options.Any(option => option.Value == "Published"));
        Assert.Equal(42, renderer.ElementsWithClass("calendar-day "));
        await renderer.Dispatcher.InvokeAsync(async () =>
        {
            await Call(c, "ChangeView", new ChangeEventArgs { Value = "week" });
            await renderer.Refresh(c);
        });
        Assert.Contains(renderer.Components<WorkspaceFilter>(), filter => filter.Options.Any(option => option.Value == "Pending") && filter.Options.Any(option => option.Value == "Published"));
        Assert.Equal(7, renderer.ElementsWithClass("calendar-day "));
        await renderer.Dispatcher.InvokeAsync(async () =>
        {
            await Call(c, "ChangeStatus", new ChangeEventArgs { Value = "Pending" });
            await renderer.Refresh(c);
        });
        Assert.Equal("Pending", Get(c, "status"));
        Assert.Contains(renderer.Components<WorkspaceFilter>(), filter => filter.Value == "Pending");
        Assert.Contains(renderer.Components<WorkspaceFilter>(), filter => filter.Options.Any(option => option.Value == "Pending") && filter.Options.Any(option => option.Value == "Published"));
        Assert.False((bool)Get(c, "busy")!);
    }

    [Fact]
    public async Task Account_change_during_post_save_reload_cannot_restore_previous_account_detail()
    {
        await using var f = new Fixture();
        await using var renderer = new StateRenderer(f.Services);
        var c = await f.Rendered(renderer);
        await renderer.Dispatcher.InvokeAsync(async () => { await Call(c, "Edit", f.Event); Set(c, "title", "Evento da conta anterior"); });
        f.DelayRangeOnce = true;
        var saving = renderer.Dispatcher.InvokeAsync(() => Call(c, "Save"));
        await f.RangeStarted.Task.WaitAsync(TimeSpan.FromSeconds(5));
        f.AccountId = 8;
        await renderer.Dispatcher.InvokeAsync(() => f.Session.SignInAsync(new("other@example.test", "test-password")));
        f.ReleaseRange.SetResult(); await saving;
        Assert.Null(Get(c, "viewed")); Assert.Equal("", Get(c, "title"));
    }

    [Fact]
    public async Task Admin_section_switch_uses_calendar_guard_for_dirty_and_busy_drafts()
    {
        await using var f = new Fixture(); var c = await f.Open(); using var cleanup = c;
        using var panel = await f.Panel(c);
        await Call(c, "New"); Set(c, "title", "Evento por guardar");
        f.Js.Confirm = false; await Call(panel, "NavigateAsync", "InstitutionProfile");
        Assert.Equal("Calendar", Get(panel, "area"));
        Set(c, "busy", true); f.Js.Confirm = true; await Call(panel, "NavigateAsync", "InstitutionProfile");
        Assert.Equal("Calendar", Get(panel, "area"));
        Set(c, "busy", false); await Call(panel, "NavigateAsync", "InstitutionProfile");
        Assert.Equal("InstitutionProfile", Get(panel, "area"));
    }

    [Fact]
    public async Task Lost_state_ack_is_read_confirmed_without_reapplying_the_transition()
    {
        await using var f = new Fixture(); var c = await f.Open(); using var cleanup = c;
        await Call(c, "Open", f.Event); f.LoseActionAck = true;
        await Call(c, "Change", f.Event, "cancel");
        Assert.NotNull(Get(c, "pendingAction")); Assert.False(await c.ConfirmLeaveAsync());
        await Call(c, "ConfirmAction");
        Assert.Null(Get(c, "pendingAction")); Assert.Equal("Cancelled", ((EventResponse)Get(c, "viewed")!).Status);
        Assert.Equal(1, f.Writes);
    }

    [Fact]
    public async Task Declining_discard_keeps_period_and_form_then_accepting_moves()
    {
        await using var f = new Fixture(); var c = await f.Open(); using var cleanup = c;
        await Call(c, "New"); Set(c, "title", "Visita por guardar");
        var anchor = Get(c, "anchor");
        f.Js.Confirm = false; await Call(c, "Move", 1);
        Assert.Equal(anchor, Get(c, "anchor")); Assert.Equal("Visita por guardar", Get(c, "title"));
        Assert.False(await c.ConfirmLeaveAsync());
        f.Js.Confirm = true; await Call(c, "Move", 1);
        Assert.NotEqual(anchor, Get(c, "anchor")); Assert.False((bool)Get(c, "editing")!);
    }

    [Fact]
    public async Task Failed_range_change_keeps_confirmed_period_rows_and_day()
    {
        await using var f = new Fixture(); var c = await f.Open(); using var cleanup = c;
        var anchor = Get(c, "anchor"); var day = Get(c, "day"); var rows = Get(c, "rows");
        f.FailRange = true; await Call(c, "Move", 1);
        Assert.Equal(anchor, Get(c, "anchor")); Assert.Equal(day, Get(c, "day")); Assert.Same(rows, Get(c, "rows"));
        Assert.NotNull(Get(c, "error"));
    }

    [Fact]
    public async Task Lost_update_ack_freezes_navigation_and_read_confirms_without_second_write()
    {
        await using var f = new Fixture(); var c = await f.Open(); using var cleanup = c;
        await Call(c, "Edit", f.Event); Set(c, "title", "Título confirmado");
        f.LoseUpdateAck = true; await Call(c, "Save");
        Assert.NotNull(Get(c, "pendingUpdate")); Assert.False(await c.ConfirmLeaveAsync()); Assert.False(await f.Guard.CanChangeAsync());
        await Call(c, "Save");
        Assert.Equal(1, f.Writes); Assert.True(f.DetailReads > 0);
        Assert.Null(Get(c, "pendingUpdate")); Assert.False((bool)Get(c, "editing")!);
    }

    [Fact]
    public async Task Busy_or_uncertain_creation_blocks_period_status_view_and_new_draft()
    {
        await using var f = new Fixture(); var c = await f.Open(); using var cleanup = c;
        await Call(c, "New"); Set(c, "title", "Pedido imutável");
        f.LoseCreateAck = true; await Call(c, "Save");
        var request = Get(c, "pendingCreate"); var anchor = Get(c, "anchor");
        await Call(c, "Move", 1); await Call(c, "ChangeView", new ChangeEventArgs { Value = "week" });
        await Call(c, "ChangeStatus", new ChangeEventArgs { Value = "Pending" }); await Call(c, "New");
        Assert.Same(request, Get(c, "pendingCreate")); Assert.Equal(anchor, Get(c, "anchor"));
        Assert.False((bool)Get(c, "week")!); Assert.Equal("Published", Get(c, "status"));
        Assert.False(await c.ConfirmLeaveAsync());
    }

    static object? Get(object c, string name) => ExistingEditorAccountGuardTests.Get(c, name);
    static void Set(object c, string name, object value) => ExistingEditorAccountGuardTests.Set(c, name, value);
    static async Task Call(object c, string name, params object[] args)
    {
        for (var type = c.GetType(); type is not null; type = type.BaseType)
            if (type.GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.DeclaredOnly) is { } method)
            { if (method.Invoke(c, args) is Task task) await task; return; }
        throw new InvalidOperationException(name);
    }

    sealed class StateCalendar : SchoolCalendar { protected override void BuildRenderTree(RenderTreeBuilder builder) { } }
    sealed class StateRenderer(IServiceProvider services) : Renderer(services, NullLoggerFactory.Instance)
    {
        int root;
        public override Dispatcher Dispatcher { get; } = Dispatcher.CreateDefault();
        public Task Open(IComponent component) => RenderRootComponentAsync(root = AssignRootComponentId(component));
        public Task Refresh(IComponent component) => RenderRootComponentAsync(root);
        public IReadOnlyList<T> Components<T>() where T : class => ComponentsFor(root).OfType<T>().ToArray();
        IEnumerable<IComponent> ComponentsFor(int componentId)
        {
            var frames = GetCurrentRenderTreeFrames(componentId);
            foreach(var frame in frames.Array.Take(frames.Count))
                if(frame.FrameType == RenderTreeFrameType.Component)
                {
                    yield return frame.Component;
                    foreach(var nested in ComponentsFor(frame.ComponentId)) yield return nested;
                }
        }
        public int Elements(string name) => GetCurrentRenderTreeFrames(root).Array.Take(GetCurrentRenderTreeFrames(root).Count).Count(f => f.FrameType == RenderTreeFrameType.Element && f.ElementName == name);
        public int ElementsWithClass(string prefix) => GetCurrentRenderTreeFrames(root).Array.Take(GetCurrentRenderTreeFrames(root).Count).Count(f => f.FrameType == RenderTreeFrameType.Attribute && f.AttributeName == "class" && f.AttributeValue is string value && value.StartsWith(prefix, StringComparison.Ordinal));
        protected override Task UpdateDisplayAsync(in RenderBatch renderBatch) => Task.CompletedTask;
        protected override void HandleException(Exception exception) => throw exception;
    }

    sealed class Fixture : HttpMessageHandler, IAsyncDisposable
    {
        readonly ServiceProvider services;
        public IServiceProvider Services => services;
        public IdentitySession Session => services.GetRequiredService<IdentitySession>();
        public readonly TestJsRuntime Js = new();
        public bool FailRange, LoseUpdateAck, LoseCreateAck, LoseActionAck;
        public bool DelayRangeOnce;
        public int AccountId = 7;
        public string Role = "InstitutionAdmin";
        public readonly TaskCompletionSource RangeStarted = new(TaskCreationOptions.RunContinuationsAsynchronously), ReleaseRange = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public int Writes, DetailReads;
        public EventResponse Event = new(3, "Visita", "Museu", "Lisboa", DateTimeOffset.Parse("2026-12-11T09:00:00Z"), DateTimeOffset.Parse("2026-12-11T10:00:00Z"), "Published", 1, 7);
        public AccountChangeGuard Guard => services.GetRequiredService<AccountChangeGuard>();
        public Fixture()
        {
            var registrations = new ServiceCollection();
            registrations.AddSingleton<Microsoft.JSInterop.IJSRuntime>(Js);
            registrations.AddSingleton<NavigationManager>(new TestNavigation());
            registrations.AddMemoryIdentitySession("https://example.test/", false);
            registrations.AddScoped(_ => new HttpClient(this, false) { BaseAddress = new Uri("https://example.test/") });
            services = registrations.BuildServiceProvider();
        }
        public async Task<SchoolCalendar> Open(int? initialEvent = null)
        {
            await services.GetRequiredService<IdentitySession>().SignInAsync(new("admin@example.test", "test-password"));
            var c = new SchoolCalendar();
            typeof(SchoolCalendar).GetProperty("InitialEventId")!.SetValue(c, initialEvent);
            foreach (var p in typeof(SchoolCalendar).GetProperties(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic))
                if (p.GetCustomAttribute<InjectAttribute>() is not null) p.SetValue(c, services.GetRequiredService(p.PropertyType));
            await Call(c, "OnInitializedAsync"); return c;
        }
        public async Task<SchoolCalendar> Rendered(StateRenderer renderer, bool realMarkup = false)
        {
            await Session.SignInAsync(new("admin@example.test", "test-password"));
            SchoolCalendar c = realMarkup ? new SchoolCalendar() : new StateCalendar();
            for (var type = c.GetType(); type is not null; type = type.BaseType)
                foreach (var p in type.GetProperties(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
                    if (p.GetCustomAttribute<InjectAttribute>() is not null) p.SetValue(c, services.GetRequiredService(p.PropertyType));
            await renderer.Dispatcher.InvokeAsync(() => renderer.Open(c));
            return c;
        }
        public async Task<InstitutionPanel> Panel(SchoolCalendar calendar)
        {
            var panel = new InstitutionPanel();
            for (var type = typeof(InstitutionPanel); type is not null; type = type.BaseType)
                foreach (var p in type.GetProperties(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
                    if (p.GetCustomAttribute<InjectAttribute>() is not null) p.SetValue(panel, services.GetRequiredService(p.PropertyType));
            await Call(panel, "OnInitialized");
            Set(panel, "setup", new InstitutionSetupResponse(2, "Escola", "School", null, "2026/2027", true, 1, "2026/2027"));
            Set(panel, "subscription", new InstitutionSubscriptionResponse("Demonstration", null, null, 2));
            Set(panel, "area", "Calendar"); Set(panel, "calendar", calendar);
            return panel;
        }
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            var path = request.RequestUri!.AbsolutePath;
            var account = new AccountResponse(AccountId, "admin@example.test", "Administrador", Role, 2);
            if (path.EndsWith("/login")) return Json(new TokenResponse("test-token", DateTime.UtcNow.AddHours(1), new string('a', 64), DateTime.UtcNow.AddDays(1), account));
            if (path.EndsWith("/me")) return Json(account);
            if (request.Method == HttpMethod.Put)
            {
                Writes++; var body = await request.Content!.ReadFromJsonAsync<UpdateEventRequest>(ct);
                Event = Event with { Title = body!.Title.Trim(), Details = body.Details?.Trim(), Location = body.Location?.Trim(), Start = body.Start, End = body.End, RowVersion = Event.RowVersion + 1 };
                if (LoseUpdateAck) throw new HttpRequestException("Lost update response");
                return Json(Event);
            }
            if (request.Method == HttpMethod.Post && LoseCreateAck) throw new HttpRequestException("Lost create response");
            if (request.Method == HttpMethod.Post && LoseActionAck)
            {
                Writes++; Event = Event with { Status = "Cancelled", RowVersion = Event.RowVersion + 1 };
                throw new HttpRequestException("Lost state response");
            }
            if (path.EndsWith("/3")) { DetailReads++; return Json(Event); }
            if (DelayRangeOnce) { DelayRangeOnce = false; RangeStarted.SetResult(); await ReleaseRange.Task; }
            if (FailRange) return new(HttpStatusCode.ServiceUnavailable);
            return Json(new CalendarPageResponse([Event], 1, 1, 30));
        }
        static HttpResponseMessage Json<T>(T body) => new(HttpStatusCode.OK) { Content = JsonContent.Create(body) };
        public async ValueTask DisposeAsync() { await services.DisposeAsync(); Dispose(); }
    }

    sealed class TestNavigation : NavigationManager
    {
        public TestNavigation() => Initialize("https://example.test/", "https://example.test/");
        protected override void SetNavigationLockState(bool value) { }
    }
}
