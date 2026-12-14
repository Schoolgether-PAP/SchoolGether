using System.Net;
using System.Net.Http.Json;
using System.Reflection;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.JSInterop;
using SchoolGether.ApiClient.Identity;
using SchoolGether.Contracts.Identity;
using SchoolGether.Contracts.Learning;
using SchoolGether.Web.Identity;
using SchoolGether.Web.Learning;

namespace SchoolGether.Web.Tests;

public sealed class TeachingMaterialsRecoveryTests
{
    [Fact]
    public async Task Lost_update_acknowledgement_is_read_confirmed_without_a_second_write()
    {
        using var fixture = new Fixture(); using var component = await fixture.Open();
        await Call(component, "Edit", fixture.Saved);
        Set(component, "title", "Conteúdo revisto");
        fixture.LoseUpdate = true;
        await Call(component, "Save");
        Assert.False(await component.ConfirmLeaveAsync());
        Assert.False(await fixture.Guard.CanChangeAsync());
        fixture.LoseUpdate = false;
        await Call(component, "Save");
        Assert.Equal(1, fixture.Writes);
        Assert.Null(Get<object?>(component, "pendingUpdate"));
        Assert.False(Get<bool>(component, "editing"));
        Assert.Equal("Conteúdo revisto", Get<LearningMaterialResponse>(component, "viewed").Title);
    }

    [Fact]
    public async Task Conflict_preserves_draft_until_explicit_review_and_discard_is_respected()
    {
        using var fixture = new Fixture(); using var component = await fixture.Open();
        await Call(component, "Edit", fixture.Saved);
        Set(component, "title", "Rascunho local"); fixture.Conflict = true;
        await Call(component, "Save");
        Assert.True(Get<bool>(component, "conflict"));
        Assert.Equal("Rascunho local", Get<string>(component, "title"));
        fixture.Js.Confirm = false;
        await Call(component, "Cancel"); Assert.True(Get<bool>(component, "editing"));
        await Call(component, "ReloadEdit"); Assert.Equal("Rascunho local", Get<string>(component, "title"));
        fixture.Saved = fixture.Saved with { Title = "Versão do servidor", RowVersion = 5 };
        fixture.Js.Confirm = true;
        await Call(component, "ReloadEdit");
        Assert.Equal("Versão do servidor", Get<string>(component, "title"));
        Assert.False(Get<bool>(component, "conflict"));
    }

    [Fact]
    public async Task New_filters_reset_pagination_instead_of_skipping_matching_results()
    {
        using var fixture = new Fixture(); using var component = await fixture.Open();
        await Call(component, "Next"); Assert.Equal(2, Get<int>(component, "page"));
        Set(component, "search", "ficha & aula"); Set(component, "filterClass", (int?)2);
        await Call(component, "Next");
        Assert.Equal(1, Get<int>(component, "page"));
        Assert.Contains("search=ficha%20%26%20aula", fixture.ListPath);
        Assert.Contains("classId=2", fixture.ListPath);
    }

    [Fact]
    public async Task All_years_search_reaches_both_authorized_contexts_and_materials_endpoints()
    {
        using var fixture = new Fixture(); using var component = await fixture.Open();
        Set(component, "search", "Programação");
        await Call(component, "SearchAllYears");
        Assert.Contains("allYears=true", fixture.ListPath);
        Assert.Contains("allYears=true", fixture.ContextPath);
        Assert.Contains("search=Programa", fixture.ListPath);
    }

    [Fact]
    public async Task New_from_empty_search_preserves_the_query_as_a_real_editable_title()
    {
        using var fixture = new Fixture(); using var component = await fixture.Open();
        Set(component, "search", "  Ficha de funções  ");
        await Call(component, "CreateFromSearch");
        Assert.True(Get<bool>(component, "editing"));
        Assert.Equal("Ficha de funções", Get<string>(component, "title"));
        Assert.Equal(0, fixture.Writes);
    }

    [Fact]
    public async Task Typing_during_an_inflight_search_eventually_requests_the_latest_query()
    {
        using var fixture = new Fixture(); using var component = await fixture.Open();
        var gate = fixture.HoldList = new(TaskCreationOptions.RunContinuationsAsynchronously);
        fixture.ListEntered = new(TaskCreationOptions.RunContinuationsAsynchronously);
        Set(component, "search", "primeira");
        var first = Call(component, "Search");
        await fixture.ListEntered.Task;
        Set(component, "search", "mais recente");
        await Call(component, "Search");
        gate.SetResult();
        await first;
        Assert.Contains("search=mais%20recente", fixture.ListPath);
        Assert.Equal("mais recente", Get<string>(component, "appliedSearch"));
        Assert.False(Get<bool>(component, "busy"));
    }

    private static void Set(object target, string field, object? value) => target.GetType().GetField(field, BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(target, value);
    private static T Get<T>(object target, string field) => (T)target.GetType().GetField(field, BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(target)!;
    private static async Task Call(object target, string method, params object?[] args)
    {
        var result = target.GetType().GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(target, args);
        if (result is Task task) await task;
    }

    private sealed class Fixture : HttpMessageHandler
    {
        private readonly ServiceProvider services;
        public readonly TestJsRuntime Js = new();
        public LearningMaterialResponse Saved = new(17, Guid.NewGuid(), 1, 2, 3, "2026/2027", "Ficha", "Conteúdo", null, false, false, 1);
        public bool LoseUpdate, Conflict;
        public int Writes;
        public string ListPath = "", ContextPath = "";
        public TaskCompletionSource? HoldList, ListEntered;
        public AccountChangeGuard Guard => services.GetRequiredService<AccountChangeGuard>();
        public Fixture()
        {
            var registrations = new ServiceCollection();
            registrations.AddMemoryIdentitySession("https://example.test/", false);
            registrations.AddSingleton<IJSRuntime>(Js);
            registrations.AddScoped(_ => new HttpClient(this, false) { BaseAddress = new("https://example.test/") });
            services = registrations.BuildServiceProvider();
        }
        public async Task<TeachingMaterials> Open()
        {
            await services.GetRequiredService<IdentitySession>().SignInAsync(new("teacher@example.test", "test-password"));
            var component = new TeachingMaterials();
            foreach (var property in component.GetType().GetProperties(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic))
                if (property.GetCustomAttribute<InjectAttribute>() is not null) property.SetValue(component, services.GetRequiredService(property.PropertyType));
            Set(component, "year", "2026/2027"); await Call(component, "OnInitializedAsync"); return component;
        }
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            var path = request.RequestUri!.PathAndQuery;
            var account = new AccountResponse(7, "teacher@example.test", "Professor", "Teacher", 2);
            if (path.EndsWith("/login")) return Json(new TokenResponse("token", DateTime.UtcNow.AddHours(1), new string('a', 64), DateTime.UtcNow.AddDays(1), account));
            if (path.EndsWith("/me")) return Json(account);
            if (path.Contains("/contexts")) { ContextPath=path; return Json(new[] { new LearningContextResponse(1, "Curso", 2, "12 A", 3, "Programação", 3, "2026/2027") }); }
            if (request.Method == HttpMethod.Put)
            {
                if (Conflict) return new(HttpStatusCode.Conflict);
                var input = (await request.Content!.ReadFromJsonAsync<UpdateLearningMaterialRequest>(ct))!;
                Writes++;
                Saved = Saved with { RowVersion = Saved.RowVersion + 1, Title = input.Title.Trim(), Content = input.Content?.Trim(), Url = string.IsNullOrWhiteSpace(input.Url) ? null : input.Url.Trim(), IsPublished = input.IsPublished };
                if (LoseUpdate) throw new HttpRequestException("Lost update acknowledgement");
                return Json(Saved);
            }
            if (path.EndsWith("/17")) return Json(Saved);
            if(HoldList is {} wait) { HoldList=null; ListEntered!.TrySetResult(); await wait.Task.WaitAsync(ct); }
            ListPath = path;
            return Json(new LearningMaterialPageResponse([Saved], 90, 1, 30));
        }
        private static HttpResponseMessage Json<T>(T body) => new(HttpStatusCode.OK) { Content = JsonContent.Create(body) };
        protected override void Dispose(bool disposing) { if (disposing) services.Dispose(); base.Dispose(disposing); }
    }
}
