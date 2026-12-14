using System.Net;
using System.Net.Http.Json;
using System.Reflection;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.RenderTree;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.JSInterop;
using SchoolGether.ApiClient.Identity;
using SchoolGether.Contracts.Identity;
using SchoolGether.Contracts.Learning;
using SchoolGether.Contracts.Support;
using SchoolGether.Web.Learning;
using SchoolGether.Web.Identity;
using SchoolGether.Web.Support;

namespace SchoolGether.Web.Tests;

#pragma warning disable BL0006
public sealed class SearchContinuationTests
{
    [Theory]
    [InlineData("initial")]
    [InlineData("page")]
    [InlineData("history")]
    public async Task Support_search_typed_during_any_list_load_is_executed_when_that_load_finishes(string operation)
    {
        using var f = new Fixture(); await f.SignIn();
        await using var renderer = new ProbeRenderer(f.Services);
        var c = f.Inject(new SilentSupport()); typeof(SupportTicketList).GetProperty("Context")!.SetValue(c, new SupportContextResponse(true, true, false, false));
        Task loading;
        if (operation == "initial") { f.Hold("/support/tickets?"); loading = renderer.Dispatcher.InvokeAsync(() => renderer.Open(c)); }
        else
        {
            await renderer.Dispatcher.InvokeAsync(() => renderer.Open(c)); f.Hold("/support/tickets?");
            loading = renderer.Dispatcher.InvokeAsync(() => Call(c, operation == "page" ? "PageAsync" : "TabAsync", operation == "page" ? (object)1 : true));
        }
        await f.Started.Task.WaitAsync(TimeSpan.FromSeconds(5));
        await renderer.Dispatcher.InvokeAsync(async () => { Set(c, "search", "projetor recente"); await Call(c, "SearchAsync"); });
        f.Release.SetResult(); await loading;
        Assert.Contains("search=projetor%20recente", f.ListPath);
        Assert.Contains("page=1", f.ListPath);
        Assert.False(Get<bool>(c, "searchQueued"));
        if (operation == "history") Assert.Contains("status=Closed", f.ListPath);
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public async Task Learning_search_typed_during_detail_read_runs_after_failure_or_return(bool plans, bool failDetail)
    {
        using var f = new Fixture(); await f.SignIn();
        using var c = plans ? (IDisposable)f.Inject(new LessonPlans()) : f.Inject(new TeachingMaterials());
        await Call(c, "OnInitializedAsync");
        f.FailDetail = failDetail; f.Hold(plans ? "/lesson-plans/18" : "/materials/17");
        var opening = Call(c, "Open", plans ? (object)f.Plan : f.Material);
        await f.Started.Task.WaitAsync(TimeSpan.FromSeconds(5));
        Set(c, "search", "consulta mais recente"); await Call(c, "Search");
        f.Release.SetResult(); await opening;
        if (!failDetail) await Call(c, "Back");
        Assert.Contains("search=consulta%20mais%20recente", f.ListPath);
        Assert.Equal("consulta mais recente", Get<string>(c, "appliedSearch"));
        Assert.False(Get<bool>(c, "searchQueued"));
        Assert.False(Get<bool>(c, "editing"));
    }

    [Fact]
    public async Task Classroom_year_reset_during_load_finishes_with_contexts_for_the_visible_year()
    {
        using var f = new Fixture(); await f.SignIn();
        using var c = f.Inject(new ClassroomOverview()); Set(c, "year", "2019/2020");
        f.Hold("/contexts?"); var loading = Call(c, "OnInitializedAsync");
        await f.Started.Task.WaitAsync(TimeSpan.FromSeconds(5));
        await Call(c, "ResetYear"); var visibleYear = Get<string>(c, "year");
        f.Release.SetResult(); await loading;
        var directory = Get<ClassroomDirectory>(c, "directory");
        Assert.NotEmpty(directory.Classes);
        Assert.All(directory.Classes, x => Assert.Equal(visibleYear, x.AcademicYear));
        Assert.Contains(Uri.EscapeDataString(visibleYear), f.ContextPath);
        Assert.NotEqual("2019/2020", visibleYear);
    }

    static MemberInfo Member(object target, string name, bool method = false)
    {
        for (var type = target.GetType(); type is not null; type = type.BaseType)
        {
            var member = method ? (MemberInfo?)type.GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.DeclaredOnly) : type.GetField(name, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.DeclaredOnly);
            if (member is not null) return member;
        }
        throw new InvalidOperationException(name);
    }
    static void Set(object target, string name, object value) => ((FieldInfo)Member(target, name)).SetValue(target, value);
    static T Get<T>(object target, string name) => (T)((FieldInfo)Member(target, name)).GetValue(target)!;
    static async Task Call(object target, string name, params object?[] values) { if (((MethodInfo)Member(target, name, true)).Invoke(target, values) is Task task) await task; }
    sealed class SilentSupport : SupportTicketList { protected override void BuildRenderTree(RenderTreeBuilder builder) { } }
    sealed class ProbeRenderer(IServiceProvider services) : Renderer(services, NullLoggerFactory.Instance)
    {
        public override Dispatcher Dispatcher { get; } = Dispatcher.CreateDefault();
        public Task Open(IComponent component) => RenderRootComponentAsync(AssignRootComponentId(component));
        protected override Task UpdateDisplayAsync(in RenderBatch renderBatch) => Task.CompletedTask;
        protected override void HandleException(Exception exception) => throw exception;
    }
    sealed class Fixture : HttpMessageHandler
    {
        readonly ServiceProvider services;
        public IServiceProvider Services => services;
        public string ListPath = "", ContextPath = "", hold = "";
        public bool FailDetail;
        public TaskCompletionSource Started = new(TaskCreationOptions.RunContinuationsAsynchronously), Release = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public LearningMaterialResponse Material = new(17, Guid.NewGuid(), 1, 2, 3, "2026/2027", "Ficha", null, null, false, false, 1);
        public LessonPlanResponse Plan = new(18, Guid.NewGuid(), 1, 2, 3, "2026/2027", "Plano", new(2026,12,13), null, null, null, false, 1);
        public Fixture()
        {
            var registrations = new ServiceCollection(); registrations.AddMemoryIdentitySession("https://example.test/", false);
            registrations.AddSingleton<IJSRuntime>(new TestJsRuntime());
            registrations.AddScoped(_ => new HttpClient(this, false) { BaseAddress = new("https://example.test/") });
            services = registrations.BuildServiceProvider();
        }
        public Task SignIn() => services.GetRequiredService<IdentitySession>().SignInAsync(new("teacher@example.test", "test-password"));
        public void Hold(string match) { hold = match; Started = new(TaskCreationOptions.RunContinuationsAsynchronously); Release = new(TaskCreationOptions.RunContinuationsAsynchronously); }
        public T Inject<T>(T component)
        {
            for(var type=component!.GetType(); type is not null; type=type.BaseType)
                foreach(var p in type.GetProperties(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
                    if(p.GetCustomAttribute<InjectAttribute>() is not null) p.SetValue(component, services.GetRequiredService(p.PropertyType));
            return component;
        }
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            var path=request.RequestUri!.PathAndQuery;
            if(hold.Length > 0 && path.Contains(hold)) { hold=""; Started.SetResult(); await Release.Task.WaitAsync(ct); }
            var account=new AccountResponse(7,"teacher@example.test","Professor","Teacher",2);
            if(path.EndsWith("/login")) return Json(new TokenResponse("token",DateTime.UtcNow.AddHours(1),new string('a',64),DateTime.UtcNow.AddDays(1),account));
            if(path.EndsWith("/me")) return Json(account);
            if(path.Contains("/contexts?"))
            {
                ContextPath=path;
                var match=System.Text.RegularExpressions.Regex.Match(path,"academicYear=([^&]+)");
                var year=match.Success?Uri.UnescapeDataString(match.Groups[1].Value):"2026/2027";
                return Json(new[]{new LearningContextResponse(1,"Curso",2,"Turma",3,"Programação",3,year)});
            }
            if(path.EndsWith("/17") || path.EndsWith("/18")) return FailDetail ? new(HttpStatusCode.ServiceUnavailable) : path.EndsWith("/17") ? Json(Material) : Json(Plan);
            ListPath=path;
            if(path.Contains("/support/")) return Json(new SupportTicketPageResponse([],50,1,20));
            if(path.Contains("/lesson-plans?")) return Json(new LessonPlanPageResponse([Plan],1,1,30));
            return Json(new LearningMaterialPageResponse([Material],1,1,30));
        }
        static HttpResponseMessage Json<T>(T body)=>new(HttpStatusCode.OK){Content=JsonContent.Create(body)};
        protected override void Dispose(bool disposing) { if(disposing)services.Dispose();base.Dispose(disposing); }
    }
}
#pragma warning restore BL0006
