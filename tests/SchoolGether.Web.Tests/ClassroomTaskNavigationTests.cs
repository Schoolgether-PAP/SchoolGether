using System.Net;
using System.Net.Http.Json;
using System.Reflection;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.RenderTree;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using SchoolGether.ApiClient.Identity;
using SchoolGether.Contracts.Coursework;
using SchoolGether.Contracts.Identity;
using SchoolGether.Contracts.Learning;
using SchoolGether.Web.Coursework;
using SchoolGether.Web.Identity;
using SchoolGether.Web.Learning;

namespace SchoolGether.Web.Tests;

#pragma warning disable BL0006 // Actual member shell and its routed child components.
public sealed class ClassroomTaskNavigationTests
{
    [Fact]
    public async Task General_tasks_menu_preserves_class_editor_when_discard_is_declined_or_file_is_pending()
    {
        await using var f = new Fixture(); await using var r = new TestRenderer(f.Services);
        await f.Open(r); await OpenClassTasks(r); var tasks = r.Find<CourseworkWorkspace>();
        await r.Dispatcher.InvokeAsync(() => Call(tasks, "New")); f.Js.Confirm = false;
        await r.Dispatcher.InvokeAsync(async () => { await Call(r.Find<MemberWorkspace>(), "Navigate", "tasks"); await r.Refresh(); });
        Assert.Same(tasks, r.Find<CourseworkWorkspace>());
        f.Js.Confirm = true; await r.Dispatcher.InvokeAsync(() => Call(tasks, "FileBlock", "task", true));
        await r.Dispatcher.InvokeAsync(async () => { await Call(r.Find<MemberWorkspace>(), "Navigate", "tasks"); await r.Refresh(); });
        Assert.Same(tasks, r.Find<CourseworkWorkspace>());
        await r.Dispatcher.InvokeAsync(async () => { await Call(tasks, "FileBlock", "task", false); await Call(r.Find<MemberWorkspace>(), "Navigate", "tasks"); await r.Refresh(); });
        Assert.NotSame(tasks, r.Find<CourseworkWorkspace>());
    }
    [Fact]
    public async Task Class_task_destination_and_return_keep_class_and_year_without_the_placeholder()
    {
        await using var f = new Fixture(); await using var r = new TestRenderer(f.Services);
        await f.Open(r); await OpenClassTasks(r);
        var tasks = r.Find<CourseworkWorkspace>();
        Assert.Equal(2, tasks.GetType().GetProperty("PreferredClass")!.GetValue(tasks) is ClassroomGroup group ? group.ClassId : -1);
        Assert.Contains("classId=2", f.LastQuery);
        Assert.DoesNotContain("Publicações", r.Text);
        await r.Dispatcher.InvokeAsync(async () => { await Call(tasks, "ReturnToClass"); await r.Refresh(); });
        var directory = (ClassroomDirectory)Get(r.Find<ClassroomOverview>(), "directory")!;
        Assert.Equal(2, directory.Selected?.ClassId); Assert.Equal("2026/2027", directory.Selected?.AcademicYear);
        Assert.DoesNotContain("Publicações", r.Text);
    }

    [Fact]
    public async Task General_tasks_menu_leaves_class_filter_and_recreates_the_workspace()
    {
        await using var f = new Fixture(); await using var r = new TestRenderer(f.Services);
        await f.Open(r); await OpenClassTasks(r); var scoped = r.Find<CourseworkWorkspace>();
        await r.Dispatcher.InvokeAsync(async () => { await Call(r.Find<MemberWorkspace>(), "Navigate", "tasks"); await r.Refresh(); });
        var general = r.Find<CourseworkWorkspace>();
        Assert.NotSame(scoped, general); Assert.Null(general.GetType().GetProperty("PreferredClass")!.GetValue(general));
        Assert.DoesNotContain("classId=", f.LastQuery);
    }

    [Fact]
    public async Task Returning_to_a_withdrawn_class_revalidates_current_contexts()
    {
        await using var f = new Fixture(); await using var r = new TestRenderer(f.Services);
        await f.Open(r); await OpenClassTasks(r); f.Contexts = [];
        await r.Dispatcher.InvokeAsync(async () => { await Call(r.Find<CourseworkWorkspace>(), "ReturnToClass"); await r.Refresh(); });
        var classes = r.Find<ClassroomOverview>();
        Assert.Null(((ClassroomDirectory)Get(classes, "directory")!).Selected);
        Assert.Contains("já não está disponível", r.Text);
    }

    [Fact]
    public async Task Class_task_destination_receives_actual_academic_year()
    {
        await using var f = new Fixture(); await using var r = new TestRenderer(f.Services);
        await f.Open(r); await OpenClassTasks(r);
        Assert.Equal("2026/2027", r.Find<CourseworkWorkspace>().InitialAcademicYear);
    }

    [Fact]
    public async Task Student_navigation_excludes_planning_and_names_enrolled_classes()
    {
        await using var f = new Fixture { Role = "Student" }; await using var r = new TestRenderer(f.Services);
        await f.Open(r);
        Assert.Contains("Turmas inscritas", r.Text);
        Assert.DoesNotContain("Planificações", r.Text);
        await r.Dispatcher.InvokeAsync(async () => { await Call(r.Find<MemberWorkspace>(), "Navigate", "plans"); await r.Refresh(); });
        Assert.NotNull(r.Find<ClassroomOverview>());
    }

    [Theory]
    [InlineData("Teacher")]
    [InlineData("Student")]
    public async Task Account_controls_are_inside_sidebar_for_each_member_role(string role)
    {
        await using var f = new Fixture { Role = role }; await using var r = new TestRenderer(f.Services);
        await f.Open(r);
        Assert.True(r.AccountControlsInsideSidebar());
    }

    static async Task OpenClassTasks(TestRenderer r)
    {
        var classes = r.Find<ClassroomOverview>();
        var group = ((ClassroomDirectory)Get(classes, "directory")!).Classes.Single(x => x.ClassId == 2);
        await r.Dispatcher.InvokeAsync(async () => { await Call(classes, "Select", group); await r.Refresh(); await Call(classes, "OpenTasks", group); await r.Refresh(); });
    }
    static object? Get(object c, string name) => c.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(c);
    static async Task Call(object c, string name, params object?[] values)
    { var result = c.GetType().GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(c, values); if (result is Task task) await task; }
    sealed class TestRenderer(IServiceProvider services) : Renderer(services, NullLoggerFactory.Instance)
    {
        int root; public override Dispatcher Dispatcher { get; } = Dispatcher.CreateDefault();
        public Task Open(IComponent c, ParameterView parameters) => RenderRootComponentAsync(root = AssignRootComponentId(c), parameters);
        public Task Refresh() => RenderRootComponentAsync(root);
        public bool AccountControlsInsideSidebar()
        {
            var frames = GetCurrentRenderTreeFrames(root);
            var aside = Array.FindIndex(frames.Array, 0, frames.Count, f => f.FrameType == RenderTreeFrameType.Element && f.ElementName == "aside");
            return aside >= 0 && frames.Array.Skip(aside + 1).Take(frames.Array[aside].ElementSubtreeLength - 1)
                .Any(f => f.FrameType == RenderTreeFrameType.Component && f.ComponentType == typeof(SchoolGether.Web.Layout.WorkspaceAccountMenu));
        }
        IEnumerable<(int Id, IComponent Component)> Components(int id)
        {
            foreach (var frame in GetCurrentRenderTreeFrames(id).Array.Take(GetCurrentRenderTreeFrames(id).Count))
                if (frame.FrameType == RenderTreeFrameType.Component)
                { yield return (frame.ComponentId, frame.Component); foreach (var child in Components(frame.ComponentId)) yield return child; }
        }
        public T Find<T>() where T : class => RootComponent is T value ? value : Components(root).Select(x => x.Component).OfType<T>().Single();
        IComponent RootComponent = default!;
        public void SetRoot(IComponent c) => RootComponent = c;
        public string Text => TextFor(root);
        string TextFor(int id) => string.Join(" ", GetCurrentRenderTreeFrames(id).Array.Take(GetCurrentRenderTreeFrames(id).Count).Select(f => f.FrameType switch { RenderTreeFrameType.Text => f.TextContent, RenderTreeFrameType.Markup => f.MarkupContent, RenderTreeFrameType.Component => TextFor(f.ComponentId), _ => "" }));
        protected override Task UpdateDisplayAsync(in RenderBatch renderBatch) => Task.CompletedTask;
        protected override void HandleException(Exception exception) => throw exception;
    }
    sealed class TestNavigation : NavigationManager
    { public TestNavigation() => Initialize("https://example.test/", "https://example.test/?view=area"); protected override void SetNavigationLockState(bool value) { } }
    sealed class Fixture : HttpMessageHandler, IAsyncDisposable
    {
        readonly ServiceProvider services; public IServiceProvider Services => services;
        public readonly TestJsRuntime Js = new();
        public LearningContextResponse[] Contexts = [new(1,"Informática",2,"12.º A",3,"Programação",3,"2026/2027"),new(1,"Informática",9,"12.º B",4,"Bases de dados",3,"2026/2027")];
        public string LastQuery = ""; public string Role = "Teacher";
        public Fixture()
        {
            var s = new ServiceCollection(); s.AddMemoryIdentitySession("https://example.test/",false);
            s.AddSingleton<Microsoft.JSInterop.IJSRuntime>(Js); s.AddSingleton<NavigationManager>(new TestNavigation());
            s.AddScoped(_ => new HttpClient(this,false) { BaseAddress = new("https://example.test/") }); services = s.BuildServiceProvider();
        }
        public async Task Open(TestRenderer r)
        {
            var session = services.GetRequiredService<IdentitySession>(); await session.SignInAsync(new("teacher@example.test","test-password"));
            var root = new MemberWorkspace();
            foreach(var p in root.GetType().GetProperties(BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public))
                if(p.GetCustomAttribute<InjectAttribute>() is not null)p.SetValue(root, services.GetRequiredService(p.PropertyType));
            r.SetRoot(root);
            await r.Dispatcher.InvokeAsync(() => r.Open(root,ParameterView.FromDictionary(new Dictionary<string,object?> { ["Account"] = session.Account })));
        }
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            var path=request.RequestUri!.AbsolutePath; var account=new AccountResponse(7,"teacher@example.test","Professor",Role,2);
            if(path.EndsWith("/login"))return Json(new TokenResponse("token",DateTime.UtcNow.AddHours(1),new string('a',64),DateTime.UtcNow.AddDays(1),account));
            if(path.EndsWith("/me"))return Json(account);
            if(path.EndsWith("/identity/photo"))return Task.FromResult(new HttpResponseMessage(HttpStatusCode.NotFound));
            if(path.EndsWith("/contexts"))return Json(Contexts);
            if(path.EndsWith("/coursework")){LastQuery=request.RequestUri.Query;return Json(new CourseworkPageResponse([],0,1,30));}
            throw new InvalidOperationException(path);
        }
        static Task<HttpResponseMessage> Json<T>(T value)=>Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK){Content=JsonContent.Create(value)});
        public async ValueTask DisposeAsync(){await services.DisposeAsync();Dispose();}
    }
}
