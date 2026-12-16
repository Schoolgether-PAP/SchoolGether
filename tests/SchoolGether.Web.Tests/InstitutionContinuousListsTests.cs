using System.Net;
using System.Net.Http.Json;
using System.Reflection;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.RenderTree;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.JSInterop;
using SchoolGether.ApiClient.Identity;
using SchoolGether.Contracts.Academic;
using SchoolGether.Contracts.Identity;
using SchoolGether.Web.Academic;
using SchoolGether.Web.Identity;
using SchoolGether.Web.Institutions;

namespace SchoolGether.Web.Tests;

#pragma warning disable BL0006
public sealed class InstitutionContinuousListsTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Academic_directory_includes_later_pages_in_global_Portuguese_name_order(bool units)
    {
        using var f = new Fixture(); await f.SignIn();
        await using var renderer = new ProbeRenderer(f.Services);
        var c = units ? (IComponent)f.Inject(new RenderUnits()) : f.Inject(new RenderCourses());
        await renderer.Dispatcher.InvokeAsync(() => renderer.Open(c, units ? 4 : null));
        var names = units ? Get<CourseUnitPageResponse>(c, "units").Items.Select(x => x.Name) : Get<CoursePageResponse>(c, "courses").Items.Select(x => x.Name);
        Assert.Equal(new[] { "Ábaco", "Biologia", "Zulu" }, names);
        Assert.DoesNotContain("Anterior", renderer.Text); Assert.DoesNotContain("Seguinte", renderer.Text);
    }

    [Fact]
    public async Task Members_from_all_pages_are_present_in_separate_teacher_and_student_sections()
    {
        using var f = new Fixture(); await f.SignIn();
        await using var renderer = new ProbeRenderer(f.Services);
        await renderer.Dispatcher.InvokeAsync(() => renderer.Open(f.Inject(new RenderMembers())));
        var text = renderer.Text;
        Assert.True(text.IndexOf("Docentes", StringComparison.Ordinal) >= 0, text);
        Assert.True(text.IndexOf("Docentes", StringComparison.Ordinal) < text.IndexOf("Docente Zulu", StringComparison.Ordinal), text);
        Assert.True(text.IndexOf("Docente Zulu", StringComparison.Ordinal) < text.IndexOf("Alunos", StringComparison.Ordinal), text);
        Assert.True(text.IndexOf("Alunos", StringComparison.Ordinal) < text.IndexOf("Aluno Ábaco", StringComparison.Ordinal), text);
        Assert.True(text.IndexOf("Aluno Ábaco", StringComparison.Ordinal) < text.IndexOf("Aluno Zulu", StringComparison.Ordinal), text);
        Assert.DoesNotContain("Anterior", text); Assert.DoesNotContain("Seguinte", text);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Failure_on_later_academic_page_keeps_confirmed_directory_and_reports_recoverable_error(bool units)
    {
        using var f = new Fixture(); await f.SignIn();
        await using var renderer = new ProbeRenderer(f.Services);
        var c = units ? (IComponent)f.Inject(new RenderUnits()) : f.Inject(new RenderCourses());
        await renderer.Dispatcher.InvokeAsync(() => renderer.Open(c, units ? 4 : null));
        var field = units ? "units" : "courses"; var confirmed = Get<object>(c, field);
        f.FailSecondPage = true;
        await renderer.Dispatcher.InvokeAsync(() => Call(c, "RetryAsync"));
        Assert.Same(confirmed, Get<object>(c, field));
        Assert.NotNull(Get<object?>(c, "Error"));
    }

    [Theory]
    [InlineData("courses", "overlap")]
    [InlineData("units", "overlap")]
    [InlineData("members", "overlap")]
    [InlineData("courses", "changed-total")]
    [InlineData("units", "changed-total")]
    [InlineData("members", "changed-total")]
    public async Task Changed_directory_snapshot_keeps_confirmed_rows_and_can_be_retried(string directory, string issue)
    {
        using var f = new Fixture(); await f.SignIn();
        await using var renderer = new ProbeRenderer(f.Services);
        IComponent c = directory switch { "courses" => f.Inject(new RenderCourses()), "units" => f.Inject(new RenderUnits()), _ => f.Inject(new RenderMembers()) };
        await renderer.Dispatcher.InvokeAsync(() => renderer.Open(c, directory == "units" ? 4 : null));
        var confirmed = Get<object>(c, directory);
        var retry = directory == "members" ? "LoadAsync" : "RetryAsync";
        f.SnapshotIssue = issue;
        await renderer.Dispatcher.InvokeAsync(() => Call(c, retry));
        Assert.Same(confirmed, Get<object>(c, directory));
        Assert.NotNull(Get<object?>(c, "Error"));
        await renderer.Dispatcher.InvokeAsync(renderer.Refresh);
        Assert.Contains(SchoolGether.Web.UiMessages.Get("Retry"), renderer.Text);

        f.SnapshotIssue = null;
        await renderer.Dispatcher.InvokeAsync(() => Call(c, retry));
        Assert.Null(Get<object?>(c, "Error"));
        var ids = directory switch {
            "courses" => Get<CoursePageResponse>(c, directory).Items.Select(x => x.Id),
            "units" => Get<CourseUnitPageResponse>(c, directory).Items.Select(x => x.Id),
            _ => Get<MemberPageResponse>(c, directory).Items.Select(x => x.Id)
        };
        Assert.Equal(directory == "members" ? new[] { 10, 8, 9 } : new[] { 3, 2, 1 }, ids);
    }

    static MemberInfo Member(object c, string name, bool method = false)
    {
        for (var t = c.GetType(); t is not null; t = t.BaseType)
        {
            var m = method ? (MemberInfo?)t.GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.DeclaredOnly) : t.GetField(name, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.DeclaredOnly);
            if (m is not null) return m;
        }
        throw new InvalidOperationException(name);
    }
    static T Get<T>(object c, string name) => (T)((FieldInfo)Member(c, name)).GetValue(c)!;
    static async Task Call(object c, string name) { if (((MethodInfo)Member(c, name, true)).Invoke(c, null) is Task task) await task; }
    sealed class RenderCourses : AcademicCourses { protected override Task OnAfterRenderAsync(bool firstRender) => Task.CompletedTask; }
    sealed class RenderUnits : AcademicCourseUnits { protected override Task OnAfterRenderAsync(bool firstRender) => Task.CompletedTask; }
    sealed class RenderMembers : InstitutionMembers { protected override Task OnAfterRenderAsync(bool firstRender) => Task.CompletedTask; }
    sealed class ProbeRenderer(IServiceProvider services) : Renderer(services, NullLoggerFactory.Instance)
    {
        int root; public override Dispatcher Dispatcher { get; } = Dispatcher.CreateDefault();
        public Task Open(IComponent c, int? courseId = null) => RenderRootComponentAsync(root = AssignRootComponentId(c), courseId is int id ? ParameterView.FromDictionary(new Dictionary<string, object?> { ["CourseId"] = id }) : ParameterView.Empty);
        public Task Refresh() => RenderRootComponentAsync(root);
        public string Text => TextFor(root);
        string TextFor(int id) => string.Join(" ", GetCurrentRenderTreeFrames(id).Array.Take(GetCurrentRenderTreeFrames(id).Count).Select(f => f.FrameType switch { RenderTreeFrameType.Text => f.TextContent, RenderTreeFrameType.Markup => f.MarkupContent, RenderTreeFrameType.Component => TextFor(f.ComponentId), _ => "" }));
        protected override Task UpdateDisplayAsync(in RenderBatch renderBatch) => Task.CompletedTask;
        protected override void HandleException(Exception exception) => throw exception;
    }
    sealed class Fixture : HttpMessageHandler
    {
        readonly ServiceProvider services; public IServiceProvider Services => services;
        public bool FailSecondPage;
        public string? SnapshotIssue;
        public Fixture()
        {
            var registrations = new ServiceCollection(); registrations.AddMemoryIdentitySession("https://example.test/", false);
            registrations.AddSingleton<IJSRuntime>(new TestJsRuntime());
            registrations.AddScoped(_ => new HttpClient(this, false) { BaseAddress = new("https://example.test/") });
            services = registrations.BuildServiceProvider();
        }
        public Task SignIn() => services.GetRequiredService<IdentitySession>().SignInAsync(new("admin@example.test", "test-password"));
        public T Inject<T>(T c)
        {
            for(var t=c!.GetType();t is not null;t=t.BaseType)
                foreach(var p in t.GetProperties(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
                    if(p.GetCustomAttribute<InjectAttribute>() is not null) p.SetValue(c, services.GetRequiredService(p.PropertyType));
            return c;
        }
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            var path=request.RequestUri!.PathAndQuery;
            var account=new AccountResponse(7,"admin@example.test","Direção","InstitutionAdmin",2);
            if(path.EndsWith("/login")) return Json(new TokenResponse("token",DateTime.UtcNow.AddHours(1),new string('a',64),DateTime.UtcNow.AddDays(1),account));
            if(path.EndsWith("/me")) return Json(account);
            bool second=path.Contains("page=2&");
            var total = second && SnapshotIssue == "changed-total" ? 4 : 3;
            var lastAcademicId = second && SnapshotIssue == "overlap" ? 1 : 3;
            var lastMemberId = second && SnapshotIssue == "overlap" ? 8 : 10;
            if(second && FailSecondPage) return Task.FromResult(new HttpResponseMessage(HttpStatusCode.ServiceUnavailable));
            CourseResponse Course(int id,string name)=>new(id,2,Guid.NewGuid(),"C"+id,name,null,true,1,DateTime.UtcNow,null);
            if(path.EndsWith("/courses/4")) return Json(Course(4,"Curso"));
            if(path.Contains("/units?"))
            {
                CourseUnitResponse Unit(int id,string name)=>new(id,2,4,Guid.NewGuid(),"U"+id,name,null,true,1,DateTime.UtcNow,null);
                return Json(new CourseUnitPageResponse(second ? [Unit(lastAcademicId,"Ábaco")] : [Unit(1,"Zulu"),Unit(2,"Biologia")],total,second?2:1,2));
            }
            if(path.Contains("/courses?")) return Json(new CoursePageResponse(second ? [Course(lastAcademicId,"Ábaco")] : [Course(1,"Zulu"),Course(2,"Biologia")],total,second?2:1,2));
            if(path.Contains("/identity/users?")) return Json(new MemberPageResponse(second ? [new(lastMemberId,"a@example.test","Aluno Ábaco","Student",2)] : [new(8,"z@example.test","Aluno Zulu","Student",2),new(9,"t@example.test","Docente Zulu","Teacher",2)],total,second?2:1,2));
            throw new InvalidOperationException(path);
        }
        static Task<HttpResponseMessage> Json<T>(T body)=>Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK){Content=JsonContent.Create(body)});
        protected override void Dispose(bool disposing) { if(disposing)services.Dispose();base.Dispose(disposing); }
    }
}
#pragma warning restore BL0006
