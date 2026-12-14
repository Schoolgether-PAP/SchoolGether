using System.Net;
using System.Net.Http.Json;
using System.Reflection;
using System.Text.Json;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using SchoolGether.ApiClient.Identity;
using SchoolGether.Contracts.Identity;
using SchoolGether.Contracts.Learning;
using SchoolGether.Web.Identity;
using SchoolGether.Web.Learning;

namespace SchoolGether.Web.Tests;

public sealed class LearningRequestRecoveryTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Put_timeout_keeps_frozen_version_and_reads_before_retrying(bool lesson)
    {
        using var f = new Fixture(lesson); using var c = await f.Open();
        await Call(c, "Edit", f.Saved); Set(c, "title", "Frozen title");
        f.PutStatus = HttpStatusCode.RequestTimeout;
        await Call(c, "Save");
        var pending = Get(c, "pendingUpdate"); Assert.NotNull(pending);
        Assert.False(await f.Guard.CanChangeAsync()); Assert.False(await Leave(c));
        Set(c, "title", "Changed after sending"); f.PutStatus = null;
        await Call(c, "Save");
        Assert.Equal(1, f.Reads); Assert.Equal(2, f.Updates.Count);
        Assert.Equal(f.Updates[0], f.Updates[1]);
        Assert.Contains("\"rowVersion\":1", f.Updates[1]);
        Assert.Equal(f.ClientId, lesson ? ((LessonPlanResponse)f.Saved).ClientId : ((LearningMaterialResponse)f.Saved).ClientId);
        Assert.Null(Get(c, "pendingUpdate")); Assert.False((bool)Get(c, "editing")!);
    }

    [Theory]
    [InlineData(false, 403)] [InlineData(true, 403)]
    [InlineData(false, 404)] [InlineData(true, 404)]
    [InlineData(false, 408)] [InlineData(true, 408)]
    [InlineData(false, 409)] [InlineData(true, 409)]
    [InlineData(false, 429)] [InlineData(true, 429)]
    [InlineData(false, 500)] [InlineData(true, 500)]
    public async Task Failed_reconciliation_keeps_guard_and_later_confirms_commit_without_another_put(bool lesson, int status)
    {
        using var f = new Fixture(lesson); using var c = await f.Open();
        await Call(c, "Edit", f.Saved); Set(c, "title", "Committed title"); f.LoseAck = true;
        await Call(c, "Save"); var pending = Get(c, "pendingUpdate"); Assert.NotNull(pending);
        Set(c, "title", "Changed after sending"); f.GetStatus = (HttpStatusCode)status;
        await Call(c, "Save");
        Assert.Same(pending, Get(c, "pendingUpdate"));
        Assert.False(await Leave(c)); Assert.False(await f.Guard.CanChangeAsync());
        Assert.False((bool)Get(c, "conflict")!);
        f.GetStatus = null; await Call(c, "Save");
        Assert.Single(f.Updates); Assert.Equal(2, f.Reads);
        Assert.Null(Get(c, "pendingUpdate")); Assert.False((bool)Get(c, "editing")!);
        Assert.True(await Leave(c)); Assert.True(await f.Guard.CanChangeAsync());
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Creation_timeout_then_refusal_keeps_same_key_payload_and_guard(bool lesson)
    {
        using var f = new Fixture(lesson); using var c = await f.Open();
        await Call(c, "New"); Set(c, "contextKey", "1:2:3"); Set(c, "title", "Original create");
        f.PostStatus = HttpStatusCode.RequestTimeout; await Call(c, "Save");
        Assert.False(await Leave(c)); Assert.False(await f.Guard.CanChangeAsync());
        Set(c, "title", "Changed after sending"); f.PostStatus = HttpStatusCode.Forbidden;
        await Call(c, "Save"); Assert.False(await Leave(c)); Assert.False(await f.Guard.CanChangeAsync());
        f.PostStatus = null; await Call(c, "Save");
        Assert.Equal(3, f.Creates.Count); Assert.All(f.Creates, body => Assert.Equal(f.Creates[0], body));
        using var created = JsonDocument.Parse(f.Creates[0]);
        Assert.NotEqual(Guid.Empty, created.RootElement.GetProperty("clientId").GetGuid());
        Assert.False((bool)Get(c, "editing")!); Assert.True(await f.Guard.CanChangeAsync());
    }

    static object? Get(object c, string name) => c.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(c);
    static void Set(object c, string name, object value) => c.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(c, value);
    static Task<bool> Leave(object c) => c is LessonPlans p ? p.ConfirmLeaveAsync() : ((TeachingMaterials)c).ConfirmLeaveAsync();
    static async Task Call(object c, string name, params object[] args)
    {
        if (c.GetType().GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(c, args) is Task task) await task;
    }

    sealed class Fixture : HttpMessageHandler
    {
        readonly bool lesson;
        readonly ServiceProvider services;
        public readonly Guid ClientId = Guid.NewGuid();
        public object Saved;
        public HttpStatusCode? PutStatus, GetStatus, PostStatus;
        public bool LoseAck;
        public int Reads;
        public List<string> Updates = [], Creates = [];
        public AccountChangeGuard Guard => services.GetRequiredService<AccountChangeGuard>();
        public Fixture(bool lesson)
        {
            this.lesson = lesson;
            Saved = lesson
                ? new LessonPlanResponse(17, ClientId, 1, 2, 3, "2026/2027", "Title", new(2026, 12, 12), "Objectives", "Content", "Resources", false, 1)
                : new LearningMaterialResponse(17, ClientId, 1, 2, 3, "2026/2027", "Title", "Content", null, false, false, 1);
            var registrations = new ServiceCollection();
            registrations.AddMemoryIdentitySession("https://example.test/", false);
            registrations.AddSingleton<Microsoft.JSInterop.IJSRuntime>(new TestJsRuntime());
            registrations.AddScoped(_ => new HttpClient(this, false) { BaseAddress = new("https://example.test/") });
            services = registrations.BuildServiceProvider();
        }
        public async Task<IDisposable> Open()
        {
            await services.GetRequiredService<IdentitySession>().SignInAsync(new("teacher@example.test", "test-password"));
            var c = lesson ? (IDisposable)new LessonPlans() : new TeachingMaterials();
            foreach (var p in c.GetType().GetProperties(BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public))
                if (p.GetCustomAttribute<InjectAttribute>() is not null) p.SetValue(c, services.GetRequiredService(p.PropertyType));
            Set(c, "year", "2026/2027"); await Call(c, "OnInitializedAsync"); return c;
        }
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            var path = request.RequestUri!.AbsolutePath;
            var account = new AccountResponse(7, "teacher@example.test", "Teacher", "Teacher", 2);
            if (path.EndsWith("/login")) return Json(new TokenResponse("token", DateTime.UtcNow.AddHours(1), new string('a', 64), DateTime.UtcNow.AddDays(1), account));
            if (path.EndsWith("/me")) return Json(account);
            if (path.EndsWith("/contexts")) return Json(new[] { new LearningContextResponse(1, "Course", 2, "Class", 3, "Unit", 3, "2026/2027") });
            if (request.Method == HttpMethod.Put || request.Method == HttpMethod.Post)
            {
                var body = await request.Content!.ReadAsStringAsync(ct);
                (request.Method == HttpMethod.Put ? Updates : Creates).Add(body);
                if ((request.Method == HttpMethod.Put ? PutStatus : PostStatus) is { } status) return new(status);
                if (request.Method == HttpMethod.Put)
                {
                    if (lesson)
                    {
                        var r = (await request.Content.ReadFromJsonAsync<UpdateLessonPlanRequest>(ct))!;
                        Saved = ((LessonPlanResponse)Saved) with { Title = r.Title.Trim(), RowVersion = r.RowVersion + 1 };
                    }
                    else
                    {
                        var r = (await request.Content.ReadFromJsonAsync<UpdateLearningMaterialRequest>(ct))!;
                        Saved = ((LearningMaterialResponse)Saved) with { Title = r.Title.Trim(), RowVersion = r.RowVersion + 1 };
                    }
                    if (LoseAck) throw new HttpRequestException("Lost committed response");
                }
                return Json(Saved);
            }
            if (path.EndsWith("/17")) { Reads++; return GetStatus is { } status ? new(status) : Json(Saved); }
            return lesson ? Json(new LessonPlanPageResponse([(LessonPlanResponse)Saved], 1, 1, 30))
                : Json(new LearningMaterialPageResponse([(LearningMaterialResponse)Saved], 1, 1, 30));
        }
        static HttpResponseMessage Json<T>(T body) => new(HttpStatusCode.OK) { Content = JsonContent.Create(body) };
        protected override void Dispose(bool disposing) { if (disposing) services.Dispose(); base.Dispose(disposing); }
    }
}
