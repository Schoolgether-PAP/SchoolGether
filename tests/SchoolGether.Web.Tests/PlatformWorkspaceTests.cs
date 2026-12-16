using System.Net;
using System.Net.Http.Json;
using System.Reflection;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.JSInterop;
using SchoolGether.ApiClient.Identity;
using SchoolGether.ApiClient.Platform;
using SchoolGether.Contracts.Identity;
using SchoolGether.Contracts.Platform;
using SchoolGether.Web.Platform;
using SchoolGether.Web.Identity;

namespace SchoolGether.Web.Tests;

public sealed class PlatformWorkspaceTests
{
    [Fact]
    public async Task Institutions_collects_every_page_and_sorts_names_globally()
    {
        using var f = new Fixture(); await f.SignIn();
        using var c = f.Inject(new SilentInstitutions());
        await Call(c, "OnInitializedAsync");
        var result = Get<PagedResponse<PlatformInstitutionResponse>>(c, "data");
        Assert.Equal(new[] { "Alfa", "Beta" }, result.Items.Take(2).Select(x => x.Name));
        Assert.Equal("Zulu", result.Items.Last().Name);
        Assert.Equal(21, result.Total);
    }

    [Fact]
    public async Task Institutions_does_not_present_a_partial_list_as_complete_when_later_page_fails()
    {
        using var f = new Fixture { FailSecondPage = true }; await f.SignIn();
        using var c = f.Inject(new SilentInstitutions());
        await Call(c, "OnInitializedAsync");
        Assert.NotNull(typeof(PlatformView).GetProperty("Error", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(c));
        Assert.Null(Get<object?>(c, "data"));
    }

    [Fact]
    public async Task Institutions_stops_repeated_pages_instead_of_looping_or_showing_incomplete_results()
    {
        using var f = new Fixture { RepeatFirstPage = true }; await f.SignIn();
        using var c = f.Inject(new SilentInstitutions());
        await Call(c, "OnInitializedAsync");
        Assert.NotNull(typeof(PlatformView).GetProperty("Error", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(c));
        Assert.Null(Get<object?>(c, "data"));
    }

    [Fact]
    public async Task Institutions_queued_filter_replaces_all_pages_without_mixing_results()
    {
        using var f = new Fixture { HoldSecondPage = true }; await f.SignIn();
        using var c = f.Inject(new SilentInstitutions());
        var load = Call(c, "OnInitializedAsync");
        await f.Started.Task.WaitAsync(TimeSpan.FromSeconds(5));
        Set(c, "search", "Nova"); await Call(c, "SearchAsync");
        f.Release.SetResult(); await load;
        Assert.Equal(new[] { "Nova" }, Get<PagedResponse<PlatformInstitutionResponse>>(c, "data").Items.Select(x => x.Name));
    }

    [Fact]
    public async Task Institution_save_during_loading_queues_a_fresh_complete_list()
    {
        using var f = new Fixture { HoldSecondPage = true }; await f.SignIn();
        using var c = f.Inject(new SilentInstitutions());
        var load = Call(c, "OnInitializedAsync");
        await f.Started.Task.WaitAsync(TimeSpan.FromSeconds(5));
        f.Updated = true; await Call(c, "SavedAsync");
        f.Release.SetResult(); await load;
        Assert.Equal(new[] { "Nova" }, Get<PagedResponse<PlatformInstitutionResponse>>(c, "data").Items.Select(x => x.Name));
    }

    [Fact]
    public async Task Disposing_institution_list_cancels_the_pending_page_without_applying_partial_rows()
    {
        using var f = new Fixture { HoldSecondPage = true }; await f.SignIn();
        var c = f.Inject(new SilentInstitutions());
        var load = Call(c, "OnInitializedAsync");
        await f.Started.Task.WaitAsync(TimeSpan.FromSeconds(5));
        c.Dispose(); await load;
        Assert.Null(Get<object?>(c, "data"));
    }
    [Fact]
    public async Task Dashboard_exposes_distribution_counts_and_percentages_without_repeating_decorative_bars()
    {
        using var f = new Fixture(); await f.SignIn();
        await using var renderer = new HtmlRenderer(f.Services, NullLoggerFactory.Instance);
        var html = await renderer.Dispatcher.InvokeAsync(async () => (await renderer.RenderComponentAsync<PlatformDashboard>(ParameterView.FromDictionary(new Dictionary<string, object?> { ["Context"] = f.Context }))).ToHtmlString());
        Assert.Contains("66,7%", WebUtility.HtmlDecode(html));
        Assert.Contains("aria-hidden=\"true\"", html);
    }

    [Fact]
    public async Task Dashboard_empty_distribution_explains_the_empty_snapshot_without_percentages()
    {
        using var f = new Fixture { Dashboard = new(0,0,0,0,[],[]) }; await f.SignIn();
        var html = await DashboardHtml(f);
        Assert.Contains("role=\"status\"",html);
        Assert.DoesNotContain("status-label",html);
        Assert.DoesNotContain("NaN",html);
    }

    [Fact]
    public async Task Dashboard_trend_keeps_partial_month_and_actual_counts_in_an_accessible_table()
    {
        using var f = new Fixture { Dashboard = new(2,2,0,2,[new("2026-11",0),new("2026-12 (parcial)",2)],[]), Widgets = [new("institutions-trend","wide",true)] }; await f.SignIn();
        var html = await DashboardHtml(f);
        Assert.Contains("dezembro 2026 (parcial)",WebUtility.HtmlDecode(html));
        Assert.Contains("<th scope=\"row\"",html);
        Assert.Contains("width:100%",html);
        Assert.Matches("<td[^>]*>2</td>",html);
        Assert.Contains("aria-hidden=\"true\"",html);
    }

    [Fact]
    public async Task Dashboard_zero_creation_months_explain_the_empty_period_without_invalid_bar_widths()
    {
        using var f = new Fixture { Dashboard = new(2,2,0,2,[new("2026-11",0),new("2026-12 (parcial)",0)],[]), Widgets = [new("institutions-trend","wide",true)] }; await f.SignIn();
        var html = await DashboardHtml(f);
        Assert.Contains("role=\"status\"",html);
        Assert.Contains("width:0%",html);
        Assert.DoesNotContain("NaN",html);
        Assert.DoesNotContain("Infinity",html);
    }

    static async Task<string> DashboardHtml(Fixture f)
    {
        await using var renderer = new HtmlRenderer(f.Services, NullLoggerFactory.Instance);
        return await renderer.Dispatcher.InvokeAsync(async () => (await renderer.RenderComponentAsync<PlatformDashboard>(ParameterView.FromDictionary(new Dictionary<string, object?> { ["Context"] = f.Context }))).ToHtmlString());
    }
    [Theory]
    [InlineData("institution-create", "POST", "/api/v1/platform/institutions")]
    [InlineData("institution-edit", "PUT", "/api/v1/platform/institutions/5")]
    [InlineData("suspension", "PUT", "/api/v1/platform/institutions/5/suspension")]
    [InlineData("responsible", "POST", "/api/v1/platform/institutions/5/administrators")]
    [InlineData("admin-create", "POST", "/api/v1/platform/admins")]
    [InlineData("admin-edit", "PUT", "/api/v1/platform/admins/8")]
    public async Task Administrative_action_submits_the_selected_operation_and_notifies_only_after_success(string kind, string method, string path)
    {
        using var f = new Fixture(); await f.SignIn();
        using var form = f.Inject(new PlatformMutationForm());
        var saved = 0;
        typeof(PlatformMutationForm).GetProperty("Kind")!.SetValue(form, kind);
        if (!kind.StartsWith("admin-")) typeof(PlatformMutationForm).GetProperty("Institution")!.SetValue(form, new PlatformInstitutionResponse(5,"Escola",false,null,new(2026,1,1),2,4));
        if (kind.StartsWith("admin-")) typeof(PlatformMutationForm).GetProperty("Admin")!.SetValue(form, new PlatformAdminResponse(8,"admin@example.test","Colega",false,true,[],3));
        typeof(PlatformMutationForm).GetProperty("Saved")!.SetValue(form, EventCallback.Factory.Create(new object(), () => saved++));
        await Call(form,"OnInitialized");
        Set(form,"name","  Novo nome  "); Set(form,"reason","  Gestão aprovada  ");
        Set(form,"email","  novo@example.test  "); Set(form,"password","valid-password-123"); Set(form,"confirmed",true);
        if(kind.StartsWith("admin-")) await Call(form,"Permission",PlatformPermissions.SupportManage,true);
        await Call(form,"SaveAsync");
        Assert.Equal(1,saved);
        Assert.Equal(method,f.MutationMethod); Assert.Equal(path,f.MutationPath);
        var body = System.Text.Json.JsonDocument.Parse(f.MutationBody!).RootElement;
        if(kind != "suspension") Assert.Equal("Novo nome",body.GetProperty("name").GetString());
        if(kind != "admin-create") Assert.Equal("Gestão aprovada",body.GetProperty("reason").GetString());
        if(kind is "institution-edit" or "suspension") Assert.Equal(4,body.GetProperty("rowVersion").GetInt64());
        if(kind == "suspension") Assert.True(body.GetProperty("isSuspended").GetBoolean());
        if(kind == "admin-edit") Assert.Equal(3,body.GetProperty("rowVersion").GetInt64());
        if(kind is "responsible" or "admin-create") Assert.Equal("novo@example.test",body.GetProperty("email").GetString());
        if(kind.StartsWith("admin-")) Assert.Equal(new[]{"support.manage","support.read"},body.GetProperty("permissions").EnumerateArray().Select(x=>x.GetString()).Order());
    }

    [Fact]
    public async Task Unconfirmed_suspension_does_not_send_a_request()
    {
        using var f = new Fixture(); await f.SignIn();
        using var form = f.Inject(new PlatformMutationForm());
        typeof(PlatformMutationForm).GetProperty("Kind")!.SetValue(form,"suspension");
        typeof(PlatformMutationForm).GetProperty("Institution")!.SetValue(form,new PlatformInstitutionResponse(5,"Escola",false,null,new(2026,1,1),2,4));
        await Call(form,"OnInitialized"); Set(form,"reason","Revisão");
        await Call(form,"SaveAsync");
        Assert.Null(f.MutationPath);
    }
    static MemberInfo Member(object c, string name, bool method = false)
    {
        for (var t = c.GetType(); t is not null; t = t.BaseType)
        {
            var member = method ? (MemberInfo?)t.GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.DeclaredOnly) : t.GetField(name, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.DeclaredOnly);
            if (member is not null) return member;
        }
        throw new InvalidOperationException(name);
    }
    static T Get<T>(object c, string name) => (T)((FieldInfo)Member(c, name)).GetValue(c)!;
    static void Set(object c, string name, object value) => ((FieldInfo)Member(c, name)).SetValue(c, value);
    static async Task Call(object c, string name, params object?[] args) { if (((MethodInfo)Member(c, name, true)).Invoke(c, args) is Task task) await task; }
    sealed class SilentInstitutions : PlatformInstitutions { protected override void BuildRenderTree(RenderTreeBuilder builder) { } }
    sealed class Fixture : HttpMessageHandler
    {
        readonly ServiceProvider services;
        public IServiceProvider Services => services;
        public PlatformContextResponse Context = new(7, true, [], 1);
        public PlatformDashboardResponse Dashboard = new(3,2,1,7,[],[]);
        public DashboardWidget[] Widgets = [new("institutions-status","small",true)];
        public bool FailSecondPage, RepeatFirstPage, HoldSecondPage, Updated;
        public string? MutationMethod, MutationPath, MutationBody;
        public TaskCompletionSource Started = new(TaskCreationOptions.RunContinuationsAsynchronously), Release = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public Fixture()
        {
            var registrations = new ServiceCollection(); registrations.AddMemoryIdentitySession("https://example.test/", false);
            registrations.AddSingleton<IJSRuntime>(new TestJsRuntime());
            registrations.AddScoped(_ => new HttpClient(this, false) { BaseAddress = new("https://example.test/") });
            registrations.AddScoped<PlatformApiClient>();
            services = registrations.BuildServiceProvider();
        }
        public Task SignIn() => services.GetRequiredService<IdentitySession>().SignInAsync(new("master@example.test", "test-password"));
        public T Inject<T>(T c) where T : PlatformView
        {
            typeof(PlatformView).GetProperty("Context")!.SetValue(c, Context);
            for(var t=c.GetType(); t is not null; t=t.BaseType)
                foreach(var p in t.GetProperties(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
                    if(p.GetCustomAttribute<InjectAttribute>() is not null) p.SetValue(c, services.GetRequiredService(p.PropertyType));
            return c;
        }
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            var path=request.RequestUri!.PathAndQuery;
            var account=new AccountResponse(7,"master@example.test","Master","PlatformAdmin",null);
            if(path.EndsWith("/login")) return Json(new TokenResponse("token",DateTime.UtcNow.AddHours(1),new string('a',64),DateTime.UtcNow.AddDays(1),account));
            if(path.EndsWith("/me")) return Json(account);
            if(request.Method != HttpMethod.Get)
            {
                MutationMethod = request.Method.Method; MutationPath = request.RequestUri.AbsolutePath;
                MutationBody = await request.Content!.ReadAsStringAsync(ct);
                if(path.EndsWith("/administrators")) return Json(account);
                if(path.Contains("/admins")) return Json(new PlatformAdminResponse(8,"novo@example.test","Novo nome",false,true,["support.read","support.manage"],4));
                return Json(Institution(5,"Novo nome"));
            }
            if(path.EndsWith("/context")) return Json(Context);
            if(path.EndsWith("/dashboard/preferences")) return Json(new DashboardPreferenceResponse(1,1,Widgets));
            if(path.EndsWith("/dashboard")) return Json(Dashboard);
            if(path.Contains("search=Nova") || Updated && path.Contains("page=1&")) return Json(new PagedResponse<PlatformInstitutionResponse>([Institution(4,"Nova")],1,1,20));
            if(path.Contains("page=2&"))
            {
                if(HoldSecondPage) { Started.SetResult(); await Release.Task.WaitAsync(ct); }
                if(FailSecondPage) return new(HttpStatusCode.ServiceUnavailable);
                if(!RepeatFirstPage) return Json(new PagedResponse<PlatformInstitutionResponse>([Institution(21,"Alfa")],21,2,20));
            }
            return Json(new PagedResponse<PlatformInstitutionResponse>(new[] { Institution(1,"Zulu"), Institution(2,"Beta") }.Concat(Enumerable.Range(3,18).Select(id => Institution(id,$"Gamma {id:00}"))).ToArray(),21,1,20));
        }
        static PlatformInstitutionResponse Institution(int id,string name)=>new(id,name,false,null,new(2026,1,1),2,1);
        static HttpResponseMessage Json<T>(T body)=>new(HttpStatusCode.OK){Content=JsonContent.Create(body)};
        protected override void Dispose(bool disposing) { if(disposing)services.Dispose();base.Dispose(disposing); }
    }
}
