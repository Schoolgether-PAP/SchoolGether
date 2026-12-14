using System.Net;
using System.Net.Http.Json;
using System.Reflection;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.RenderTree;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using SchoolGether.ApiClient.Identity;
using SchoolGether.Contracts.Calendar;
using SchoolGether.Contracts.Identity;
using SchoolGether.Web.Identity;
using SchoolGether.Web.Activity;
using SchoolGether.Contracts.Coursework;

namespace SchoolGether.Web.Tests;

#pragma warning disable BL0006 // Exercise actual component rendering and lifecycle.
public sealed class ActivityOverviewTests
{
    [Fact]
    public async Task Teacher_view_shows_correction_counts_instead_of_student_results()
    {
        await using var f = new Fixture { Role = "Teacher" }; await using var r = new TestRenderer(f.Services);
        await f.Open(r);
        Assert.Contains("Próximos prazos", r.Text); Assert.Contains("Entregas por avaliar", r.Text);
        Assert.Contains("Por avaliar: 2", r.Text); Assert.DoesNotContain("Resultado zero", r.Text);
    }
    [Fact]
    public async Task Reused_task_list_keeps_old_row_bound_to_its_original_navigation_callback()
    {
        await using var f = new Fixture(); await using var r = new TestRenderer(f.Services);
        (int Version, int Id)? selected = null;
        CourseworkActivityItemResponse Item(int id) => new(id, "Tarefa", "A", "Matemática", DateTime.UtcNow, false, 0, null, null, null, null);
        var type = typeof(MemberWorkspace).Assembly.GetType("SchoolGether.Web.Activity.ActivityTaskList")!;
        var c = (IComponent)Activator.CreateInstance(type)!;
        Dictionary<string, object?> Params(int version, int id) => new() { ["Items"] = new[] { Item(id) }, ["Opened"] = EventCallback.Factory.Create<CourseworkActivityItemResponse>(new object(), value => selected = (version, value.TaskId)) };
        await r.Dispatcher.InvokeAsync(() => r.Open(c, ParameterView.FromDictionary(Params(1, 10))));
        var oldAction = r.FirstRowAction();
        await r.Dispatcher.InvokeAsync(() => r.Update(ParameterView.FromDictionary(Params(2, 20))));
        await r.Dispatcher.InvokeAsync(() => oldAction.InvokeAsync());
        Assert.Equal((1, 10), selected);
    }
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Queued_old_row_action_cannot_navigate_after_account_switch(bool failReload)
    {
        await using var f = new Fixture(); await using var r = new TestRenderer(f.Services);
        ActivityTaskTarget? target = null;
        await f.Open(r, c => c.GetType().GetProperty("TaskRequested")!.SetValue(c, EventCallback.Factory.Create<ActivityTaskTarget>(new object(), value => target = value)));
        var oldAction = r.FirstRowAction();
        f.AccountId = 8; f.FailTasks = failReload;
        await r.Dispatcher.InvokeAsync(() => f.Session.SignInAsync(new("other@example.test", "test-password")));
        await r.Dispatcher.InvokeAsync(() => oldAction.InvokeAsync());
        Assert.Null(target);
    }
    [Fact]
    public async Task Entire_task_row_requests_the_authorized_detail_id_and_selected_year()
    {
        await using var f = new Fixture(); await using var r = new TestRenderer(f.Services);
        ActivityTaskTarget? target = null;
        await f.Open(r, c => c.GetType().GetProperty("TaskRequested")!.SetValue(c, EventCallback.Factory.Create<ActivityTaskTarget>(new object(), value => target = value)));
        await r.Dispatcher.InvokeAsync(() => r.ActivateFirstRow());
        Assert.NotNull(target); Assert.Equal(10, target.TaskId); Assert.Equal("2026/2027", target.AcademicYear);
    }

    [Fact]
    public async Task Calendar_failure_keeps_tasks_and_does_not_claim_empty_calendar()
    {
        await using var f = new Fixture { FailEvents = true }; await using var r = new TestRenderer(f.Services);
        var c = await f.Open(r);
        Assert.NotNull(Get(c, "eventsError")); Assert.Null(Get(c, "events"));
        Assert.Contains("Tarefa pendente", r.Text);
        Assert.DoesNotContain("Não há eventos publicados", r.Text);
    }

    [Fact]
    public async Task Student_summary_displays_zero_assessment_and_real_calendar_independently()
    {
        await using var f = new Fixture(); await using var r = new TestRenderer(f.Services);
        var c = await f.Open(r);
        Assert.Contains("Tarefa pendente", r.Text);
        Assert.Contains("Resultado zero", r.Text);
        Assert.Matches(@"0,0\s+/\s+20", r.Text);
        Assert.Contains("Visita de estudo", r.Text);
        Assert.Contains("8", r.Text);
        Assert.Null(Get(c, "tasksError")); Assert.Null(Get(c, "eventsError"));
        Assert.Contains("from=2026-12-13T00%3A00%3A00", f.EventQuery);
        Assert.Contains("to=2026-12-20T00%3A00%3A00", f.EventQuery);
    }

    [Fact]
    public async Task Task_failure_does_not_hide_calendar_or_claim_empty_tasks()
    {
        await using var f = new Fixture { FailTasks = true }; await using var r = new TestRenderer(f.Services);
        var c = await f.Open(r);
        Assert.NotNull(Get(c, "tasksError")); Assert.Null(Get(c, "summary"));
        Assert.Contains("Visita de estudo", r.Text);
        Assert.DoesNotContain("Não tens tarefas por entregar", r.Text);
    }

    [Fact]
    public async Task Failed_refresh_keeps_confirmed_summary_but_year_switch_clears_previous_year()
    {
        await using var f = new Fixture(); await using var r = new TestRenderer(f.Services);
        var c = await f.Open(r); var confirmed = Get(c, "summary"); f.FailTasks = true;
        await r.Dispatcher.InvokeAsync(() => Call(c, "Refresh"));
        Assert.Same(confirmed, Get(c, "summary")); Assert.NotNull(Get(c, "tasksError"));
        await r.Dispatcher.InvokeAsync(() => Call(c, "ChangeYear", new ChangeEventArgs { Value = "2025/2026" }));
        Assert.Null(Get(c, "summary")); Assert.DoesNotContain("Tarefa pendente", r.Text);
    }

    [Fact]
    public async Task Old_account_response_cannot_restore_previous_summary()
    {
        await using var f = new Fixture { DelayTasks = true }; await using var r = new TestRenderer(f.Services);
        var opening = f.Open(r); await f.Started.Task.WaitAsync(TimeSpan.FromSeconds(5));
        f.AccountId = 8; f.FailTasks = true;
        await r.Dispatcher.InvokeAsync(() => f.Session.SignInAsync(new("other@example.test", "test-password")));
        f.Release.SetResult(); var c = await opening;
        Assert.Null(Get(c, "summary")); Assert.DoesNotContain("Tarefa pendente", r.Text);
    }

    static object? Get(object c, string name) => c.GetType().GetField(name, BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(c);
    static async Task Call(object c, string name, params object?[] args)
    { var result = c.GetType().GetMethod(name, BindingFlags.NonPublic | BindingFlags.Instance)!.Invoke(c, args); if (result is Task task) await task; }
    sealed class TestRenderer(IServiceProvider services) : Renderer(services, NullLoggerFactory.Instance)
    {
        int root; public override Dispatcher Dispatcher { get; } = Dispatcher.CreateDefault();
        public Task Open(IComponent c, ParameterView? parameters = null) => RenderRootComponentAsync(root = AssignRootComponentId(c), parameters ?? ParameterView.Empty);
        public Task Update(ParameterView parameters) => RenderRootComponentAsync(root, parameters);
        public string Text => TextFor(root);
        string TextFor(int id) => string.Join(" ", GetCurrentRenderTreeFrames(id).Array.Take(GetCurrentRenderTreeFrames(id).Count).Select(f => f.FrameType switch { RenderTreeFrameType.Text => f.TextContent, RenderTreeFrameType.Markup => f.MarkupContent, RenderTreeFrameType.Component => TextFor(f.ComponentId), _ => "" }));
        public Task ActivateFirstRow()
        {
            int? Row(int id)
            {
                foreach (var f in GetCurrentRenderTreeFrames(id).Array.Take(GetCurrentRenderTreeFrames(id).Count))
                    if (f.FrameType == RenderTreeFrameType.Component)
                    { if (f.ComponentType.Name == "WorkspaceRow") return f.ComponentId; if (Row(f.ComponentId) is { } child) return child; }
                return null;
            }
            var frames = GetCurrentRenderTreeFrames(Row(root)!.Value);
            var click = frames.Array.Take(frames.Count).Single(f => f.FrameType == RenderTreeFrameType.Attribute && f.AttributeName == "onclick");
            return DispatchEventAsync(click.AttributeEventHandlerId, null, new Microsoft.AspNetCore.Components.Web.MouseEventArgs());
        }
        public EventCallback FirstRowAction()
        {
            object? Find(int id)
            {
                foreach (var f in GetCurrentRenderTreeFrames(id).Array.Take(GetCurrentRenderTreeFrames(id).Count))
                    if (f.FrameType == RenderTreeFrameType.Component)
                    { if (f.ComponentType.Name == "WorkspaceRow") return f.Component; if (Find(f.ComponentId) is { } child) return child; }
                return null;
            }
            var row = Find(root)!;
            return (EventCallback)row.GetType().GetProperty("OnOpen")!.GetValue(row)!;
        }
        protected override Task UpdateDisplayAsync(in RenderBatch renderBatch) => Task.CompletedTask;
        protected override void HandleException(Exception exception) => throw exception;
    }
    sealed class FixedClock : TimeProvider { public override DateTimeOffset GetUtcNow() => DateTimeOffset.Parse("2026-12-13T10:00:00Z"); }
    sealed class Fixture : HttpMessageHandler, IAsyncDisposable
    {
        readonly ServiceProvider services; public IServiceProvider Services => services;
        public IdentitySession Session => services.GetRequiredService<IdentitySession>();
        public bool FailTasks, FailEvents, DelayTasks; public int AccountId = 7; public string EventQuery = "", Role = "Student";
        public readonly TaskCompletionSource Started = new(TaskCreationOptions.RunContinuationsAsynchronously), Release = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public Fixture()
        {
            var registrations = new ServiceCollection(); registrations.AddSingleton<Microsoft.JSInterop.IJSRuntime>(new TestJsRuntime());
            registrations.AddMemoryIdentitySession("https://example.test/", false);
            registrations.AddSingleton<TimeProvider>(new FixedClock());
            registrations.AddScoped(_ => new HttpClient(this, false) { BaseAddress = new("https://example.test/") });
            services = registrations.BuildServiceProvider();
        }
        public async Task<IComponent> Open(TestRenderer renderer, Action<IComponent>? configure = null)
        {
            await Session.SignInAsync(new("student@example.test", "test-password"));
            var type = typeof(MemberWorkspace).Assembly.GetType("SchoolGether.Web.Activity.ActivityOverview");
            Assert.NotNull(type); var c = (IComponent)Activator.CreateInstance(type)!;
            foreach (var p in type.GetProperties(BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public))
                if (p.GetCustomAttribute<InjectAttribute>() is not null) p.SetValue(c, services.GetRequiredService(p.PropertyType));
            configure?.Invoke(c);
            await renderer.Dispatcher.InvokeAsync(() => renderer.Open(c)); return c;
        }
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            var path = request.RequestUri!.AbsolutePath;
            var account = new AccountResponse(AccountId, "student@example.test", "Aluno", Role, 2);
            if (path.EndsWith("/login")) return Json(new TokenResponse("test-token", DateTime.UtcNow.AddHours(1), new string('a', 64), DateTime.UtcNow.AddDays(1), account));
            if (path.EndsWith("/me")) return Json(account);
            if (path.EndsWith("/activity"))
            {
                var fail = FailTasks;
                if (DelayTasks) { DelayTasks = false; Started.SetResult(); await Release.Task; }
                if (fail) return new(HttpStatusCode.ServiceUnavailable);
                object Item(int id, string title, decimal? grade = null) => new { TaskId = id, Title = title, ClassName = "12.º A", UnitName = "Matemática", DueAtUtc = DateTime.Parse("2026-12-14T12:00:00Z").ToUniversalTime(), IsDraft = false, PendingReviews = 2, AssessmentNumber = grade, AssessmentLabel = (string?)null, Feedback = (string?)null, Scale = new { Kind = "Numeric", Name = "Valores", Minimum = 0m, Maximum = 20m, DecimalPlaces = 1, Labels = Array.Empty<string>() } };
                return Json(new { AcademicYear = "2026/2027", GeneratedAtUtc = DateTime.Parse("2026-12-13T10:00:00Z").ToUniversalTime(), PendingCount = 8, OverdueCount = 2, ReviewCount = 2, ResultCount = 1, Pending = new[] { Item(10, "Tarefa pendente") }, Reviews = Role == "Teacher" ? new[] { Item(12, "Entrega por avaliar") } : Array.Empty<object>(), Results = new[] { Item(11, "Resultado zero", 0m) } });
            }
            EventQuery = request.RequestUri.Query;
            if (FailEvents) return new(HttpStatusCode.ServiceUnavailable);
            return Json(new CalendarPageResponse([new(3, "Visita de estudo", null, "Lisboa", DateTimeOffset.Parse("2026-12-14T09:00:00Z"), DateTimeOffset.Parse("2026-12-14T10:00:00Z"), "Published", 1, 7)], 1, 1, 30));
        }
        static HttpResponseMessage Json<T>(T body) => new(HttpStatusCode.OK) { Content = JsonContent.Create(body) };
        public async ValueTask DisposeAsync() { await services.DisposeAsync(); Dispose(); }
    }
}
