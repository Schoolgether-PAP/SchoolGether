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

// Exercise the component handlers through real typed clients and a controlled HTTP boundary.
// No production database, credentials or new UI-test dependency is required.
public sealed partial class LearningWorkspaceTests
{
    [Fact]
    public async Task Materials_from_a_subject_apply_class_and_unit_to_the_server_search()
    {
        using var fixture = new WorkspaceFixture(typeof(TeachingMaterials));
        await fixture.SignIn();
        var component = await fixture.Open(new(1, "Curso", 2, "12 A", 3, "ProgramaÃ§Ã£o", 3, "2026/2027"));
        Assert.Contains("classId=2", fixture.LastListPath);
        Assert.Contains("unitId=3", fixture.LastListPath);
        ((IDisposable)component).Dispose();
    }
    [Fact]
    public async Task Teacher_without_assignments_cannot_start_a_material()
    {
        using var fixture = new WorkspaceFixture(typeof(TeachingMaterials)) { NoContexts = true };
        await fixture.SignIn(); var component = await fixture.Open();
        await Call(component, "New");
        Assert.False(Get<bool>(component, "editing"));
        ((IDisposable)component).Dispose();
    }
    [Fact]
    public async Task Disabled_file_capability_does_not_start_upload_or_block_navigation()
    {
        using var fixture = new WorkspaceFixture(typeof(TeachingMaterials));
        await fixture.SignIn(); using var component = fixture.OpenFile();
        typeof(MaterialFile).GetProperty("Enabled")!.SetValue(component, false);
        var choose = typeof(MaterialFile).GetMethod("Choose", BindingFlags.NonPublic | BindingFlags.Instance)!;
        await (Task)choose.Invoke(component, [new Microsoft.AspNetCore.Components.Forms.InputFileChangeEventArgs([new BrowserFile()])])!;
        await Call(component, "Upload");
        Assert.Empty(fixture.FileCreates); Assert.True(await fixture.Guard.CanChangeAsync());
    }
    [Fact]
    public async Task Uncertain_file_upload_blocks_account_switch_and_retry_reuses_operation_key()
    {
        using var fixture = new WorkspaceFixture(typeof(TeachingMaterials));
        await fixture.SignIn();
        using var component = fixture.OpenFile();
        bool blocked = false;
        typeof(MaterialFile).GetProperty("BlockingChanged")!.SetValue(component, EventCallback.Factory.Create<bool>(new object(), value => blocked = value));
        var choose = typeof(MaterialFile).GetMethod("Choose", BindingFlags.NonPublic | BindingFlags.Instance)!;
        await (Task)choose.Invoke(component, [new Microsoft.AspNetCore.Components.Forms.InputFileChangeEventArgs([new BrowserFile()])])!;
        Assert.True(blocked);
        fixture.LoseFileResponse = true;
        await Call(component, "Upload");
        Assert.True(Get<bool>(component, "uncertain"));
        Assert.False(await fixture.Guard.CanChangeAsync());
        fixture.LoseFileResponse = false;
        await Call(component, "Upload");
        Assert.False(Get<bool>(component, "uncertain")); Assert.False(blocked);
        Assert.True(await fixture.Guard.CanChangeAsync());
        Assert.Equal(2, fixture.FileCreates.Count);
        var key = Get<Guid>(component, "clientId").ToString();
        Assert.All(fixture.FileCreates, body => Assert.Contains(key, body));
    }

    private sealed class BrowserFile : Microsoft.AspNetCore.Components.Forms.IBrowserFile
    {
        public string Name => "ficha.pdf";
        public DateTimeOffset LastModified => DateTimeOffset.UtcNow;
        public long Size => 8;
        public string ContentType => "application/pdf";
        public Stream OpenReadStream(long maxAllowedSize = 512000, CancellationToken cancellationToken = default) => new MemoryStream("%PDF-one"u8.ToArray());
    }
    [Fact]
    public async Task Pending_material_file_blocks_reload_pagination_and_new_editor()
    {
        using var fixture = new WorkspaceFixture(typeof(TeachingMaterials));
        await fixture.SignIn();
        var component = await fixture.Open();
        Get<HashSet<int>>(component, "fileBlocks").Add(17);
        var lastRequest = fixture.LastListPath;
        await Call(component, "Next"); await Call(component, "Search"); await Call(component, "New");
        Assert.Equal(lastRequest, fixture.LastListPath);
        Assert.Equal(1, Get<int>(component, "page")); Assert.False(Get<bool>(component, "editing"));
        Get<HashSet<int>>(component, "fileBlocks").Clear();
        await Call(component, "Next");
        Assert.Contains("page=2", fixture.LastListPath);
        ((IDisposable)component).Dispose();
    }
    [Theory]
    [InlineData(typeof(TeachingMaterials))]
    [InlineData(typeof(LessonPlans))]
    public async Task Preferred_subject_only_preselects_a_new_form_when_authorized_in_loaded_year(Type type)
    {
        using var fixture = new WorkspaceFixture(type);
        await fixture.SignIn();
        var preferred = new LearningContextResponse(1, "Curso", 2, "12 A", 3, "ProgramaÃ§Ã£o", 3, "2026/2027");
        var component = await fixture.Open(preferred);
        Assert.False(Get<bool>(component, "editing"));
        Assert.Contains("academicYear=2026%2F2027", fixture.LastListPath);
        await Call(component, "New");
        Assert.Equal("1:2:3", Get<string>(component, "contextKey"));
        ((IDisposable)component).Dispose();
        component = await fixture.Open(preferred with { UnitId = 99 });
        await Call(component, "New");
        Assert.Equal("", Get<string>(component, "contextKey"));
        ((IDisposable)component).Dispose();
    }

    [Theory]
    [InlineData(typeof(TeachingMaterials))]
    [InlineData(typeof(LessonPlans))]
    public async Task Pending_creation_keeps_its_year_and_subject_over_preferred_context(Type type)
    {
        using var fixture = new WorkspaceFixture(type);
        await fixture.SignIn();
        var component = await fixture.Open();
        await Call(component, "New");
        Set(component, "contextKey", "1:2:3");
        Set(component, "title", "Pedido pendente");
        fixture.LoseCreateResponse = true;
        await Call(component, "Save");
        ((IDisposable)component).Dispose();
        component = await fixture.Open(new(9, "Outro curso", 9, "Outra turma", 9, "Outra disciplina", 1, "2027/2028"));
        Assert.Equal("2026/2027", Get<string>(component, "year"));
        Assert.Equal("1:2:3", Get<string>(component, "contextKey"));
        Assert.True(Get<bool>(component, "editing"));
        ((IDisposable)component).Dispose();
    }

    [Theory]
    [InlineData(typeof(TeachingMaterials))]
    [InlineData(typeof(LessonPlans))]
    public async Task Failed_next_page_keeps_the_confirmed_page_and_retry_requests_that_page(Type type)
    {
        using var fixture = new WorkspaceFixture(type);
        await fixture.SignIn();
        var component = await fixture.Open();
        fixture.FailList = true;
        await Call(component, "Next");
        Assert.Equal(1, Get<int>(component, "page"));
        Assert.NotNull(Get<string?>(component, "error"));
        fixture.FailList = false;
        await Call(component, "Next");
        Assert.Equal(2, Get<int>(component, "page"));
        Assert.EndsWith("page=2", fixture.LastListPath);
        ((IDisposable)component).Dispose();
    }

    [Theory]
    [InlineData(typeof(TeachingMaterials))]
    [InlineData(typeof(LessonPlans))]
    public async Task Failed_year_search_keeps_the_previous_confirmed_page_and_year(Type type)
    {
        using var fixture = new WorkspaceFixture(type);
        await fixture.SignIn();
        var component = await fixture.Open();
        await Call(component, "Next");
        Set(component, "year", "2027/2028");
        fixture.FailList = true;
        await Call(component, "Search");
        Assert.Equal(2, Get<int>(component, "page"));
        Assert.Equal("2026/2027", Get<string>(component, "loadedYear"));
        ((IDisposable)component).Dispose();
    }

    [Theory]
    [InlineData(typeof(TeachingMaterials))]
    [InlineData(typeof(LessonPlans))]
    public async Task Lost_create_response_survives_leaving_area_and_reuses_the_same_request(Type type)
    {
        using var fixture = new WorkspaceFixture(type);
        await fixture.SignIn();
        var component = await fixture.Open();
        await Call(component, "New");
        Set(component, "contextKey", "1:2:3");
        Set(component, "title", "Aula preparada");
        fixture.LoseCreateResponse = true;
        await Call(component, "Save");
        var original = Assert.Single(fixture.Creates);
        ((IDisposable)component).Dispose();
        component = await fixture.Open();
        Assert.True(Get<bool>(component, "editing"));
        Assert.Equal("Aula preparada", Get<string>(component, "title"));
        fixture.LoseCreateResponse = false;
        await Call(component, "Save");
        Assert.Equal(2, fixture.Creates.Count);
        Assert.Equal(original, fixture.Creates[1]);
        Assert.False(Get<bool>(component, "editing"));
        ((IDisposable)component).Dispose();
        component = await fixture.Open();
        Assert.False(Get<bool>(component, "editing"));
        ((IDisposable)component).Dispose();
    }

    [Theory]
    [InlineData(typeof(TeachingMaterials))]
    [InlineData(typeof(LessonPlans))]
    public async Task Profile_refresh_preserves_pending_request_but_sign_out_clears_it(Type type)
    {
        using var fixture = new WorkspaceFixture(type);
        await fixture.SignIn();
        var component = await fixture.Open();
        await Call(component, "New");
        Set(component, "contextKey", "1:2:3");
        Set(component, "title", "Pedido pendente");
        fixture.LoseCreateResponse = true;
        await Call(component, "Save");
        ((IDisposable)component).Dispose();
        await fixture.Session.GetProfileAsync();
        component = await fixture.Open();
        Assert.True(Get<bool>(component, "editing"));
        Assert.Equal("Pedido pendente", Get<string>(component, "title"));
        ((IDisposable)component).Dispose();
        await fixture.Session.SignOutAsync();
        await fixture.SignIn();
        component = await fixture.Open();
        Assert.False(Get<bool>(component, "editing"));
        ((IDisposable)component).Dispose();
    }

    [Fact]
    public async Task Lesson_plan_conflict_preserves_fields_until_current_version_is_reviewed()
    {
        using var fixture = new WorkspaceFixture(typeof(LessonPlans)); await fixture.SignIn();
        var component = await fixture.Open(); await Call(component, "Edit", fixture.Plan);
        Set(component, "title", "O meu rascunho"); Set(component, "published", true);
        fixture.UpdateStatus = HttpStatusCode.Conflict; await Call(component, "Save");
        Assert.True(Get<bool>(component, "editing")); Assert.True(Get<bool>(component, "conflict"));
        Assert.Equal("O meu rascunho", Get<string>(component, "title"));
        fixture.Plan = fixture.Plan with { RowVersion = 2, Title = "Outra revisão" };
        await Call(component, "ReviewVersion"); await Call(component, "AcceptVersion");
        Assert.Equal("O meu rascunho", Get<string>(component, "title"));
        fixture.UpdateStatus = null; await Call(component, "Save");
        Assert.False(Get<bool>(component, "editing"));
        using var request = JsonDocument.Parse(fixture.Updates[^1]);
        Assert.Equal(2, request.RootElement.GetProperty("rowVersion").GetInt64());
        Assert.True(request.RootElement.GetProperty("isPublished").GetBoolean());
        ((IDisposable)component).Dispose();
    }

    [Fact]
    public async Task Lesson_plan_uncertain_update_blocks_leaving_and_retries_the_immutable_request()
    {
        using var fixture = new WorkspaceFixture(typeof(LessonPlans)); await fixture.SignIn();
        var component = await fixture.Open(); await Call(component, "Edit", fixture.Plan);
        Set(component, "title", "Pedido original"); fixture.LoseUpdateResponse = true;
        await Call(component, "Save");
        Assert.False(await ((LessonPlans)component).ConfirmLeaveAsync());
        Assert.False(await fixture.Guard.CanChangeAsync());
        Set(component, "title", "Alteração impedida pela interface"); fixture.LoseUpdateResponse = false;
        await Call(component, "Save");
        Assert.Equal(2, fixture.Updates.Count); Assert.Equal(fixture.Updates[0], fixture.Updates[1]);
        Assert.False(Get<bool>(component, "editing"));
        ((IDisposable)component).Dispose();
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Lesson_plan_publication_lost_acknowledgement_blocks_leaving_and_reconciles_committed_state(bool wasPublished)
    {
        using var fixture = new WorkspaceFixture(typeof(LessonPlans)); await fixture.SignIn();
        fixture.Plan = fixture.Plan with { IsPublished = wasPublished };
        var component = await fixture.Open();
        if (wasPublished) await Call(component, "Open", fixture.Plan);
        fixture.CommitUpdateBeforeLostResponse = true; fixture.LoseUpdateResponse = true;
        await Call(component, "Publish", fixture.Plan);
        Assert.True(Get<bool>(component, "editing"));
        Assert.Equal(!wasPublished, Get<bool>(component, "published"));
        Assert.False(await ((LessonPlans)component).ConfirmLeaveAsync());
        Assert.False(await fixture.Guard.CanChangeAsync());
        var pending = Get<UpdateLessonPlanRequest>(component, "pendingUpdate");
        Assert.Equal(!wasPublished, pending.IsPublished);
        Assert.Equal(1, pending.RowVersion);
        // Recovery must use the frozen intent even if local fields are changed outside the disabled form.
        Set(component, "published", wasPublished); Set(component, "title", "Changed after sending");
        fixture.LoseUpdateResponse = false;
        await Call(component, "Save");
        Assert.Single(fixture.Updates);
        Assert.False(Get<bool>(component, "editing"));
        var selected = Get<LessonPlanResponse>(component, "selected");
        Assert.Equal(!wasPublished, selected.IsPublished);
        Assert.Equal(2, selected.RowVersion); Assert.Equal("Aula", selected.Title);
        Assert.True(await ((LessonPlans)component).ConfirmLeaveAsync());
        Assert.True(await fixture.Guard.CanChangeAsync());
        ((IDisposable)component).Dispose();
    }

    [Fact]
    public async Task Lesson_plan_cancel_and_archive_respect_confirmation_and_student_handlers_cannot_write()
    {
        using var fixture = new WorkspaceFixture(typeof(LessonPlans)); await fixture.SignIn();
        var component = await fixture.Open(); await Call(component, "Edit", fixture.Plan);
        Set(component, "title", "Alterações"); fixture.Js.Confirm = false;
        await Call(component, "Cancel"); Assert.True(Get<bool>(component, "editing"));
        fixture.Js.Confirm = true; await Call(component, "Cancel"); Assert.False(Get<bool>(component, "editing"));
        fixture.Js.Confirm = false; await Call(component, "Archive", fixture.Plan); Assert.Empty(fixture.Archives);
        fixture.Js.Confirm = true; await Call(component, "Archive", fixture.Plan); Assert.Single(fixture.Archives);
        ((IDisposable)component).Dispose();
        await fixture.Session.SignOutAsync(); fixture.Role = "Student"; await fixture.SignIn(); component = await fixture.Open();
        await Call(component, "New"); await Call(component, "Save"); await Call(component, "Archive", fixture.Plan);
        Assert.False(Get<bool>(component, "editing")); Assert.Empty(fixture.Creates); Assert.Single(fixture.Archives);
        ((IDisposable)component).Dispose();
    }

    private static FieldInfo Field(object target, string name) => target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)!;
    private static T Get<T>(object target, string name) => (T)Field(target, name).GetValue(target)!;
    private static void Set(object target, string name, object value) => Field(target, name).SetValue(target, value);
    private static async Task Call(object target, string name, params object?[] args)
    {
        var result = target.GetType().GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(target, args);
        if (result is Task task) await task;
    }

    private sealed class WorkspaceFixture : HttpMessageHandler
    {
        private readonly Type componentType;
        private readonly ServiceProvider services;
        public bool NoContexts;
        public bool FailList, LoseCreateResponse, LoseFileResponse, LoseUpdateResponse, CommitUpdateBeforeLostResponse;
        public string Role = "Teacher";
        public HttpStatusCode? UpdateStatus;
        public TestJsRuntime Js { get; } = new();
        public LessonPlanResponse Plan = new(1, Guid.NewGuid(), 1, 2, 3, "2026/2027", "Aula", new(2026, 11, 26), "Objetivos", "Conteúdo", "Recursos", false, 1);
        public List<string> Updates { get; } = [];
        public List<string> Archives { get; } = [];
        public string LastListPath = "";
        public List<string> Creates { get; } = [];
        public List<string> FileCreates { get; } = [];
        public AccountChangeGuard Guard => services.GetRequiredService<AccountChangeGuard>();
        public MaterialFile OpenFile()
        {
            var component = new MaterialFile();
            typeof(MaterialFile).GetProperty("Material")!.SetValue(component, new LearningMaterialResponse(1, Guid.NewGuid(), 1, 2, 3, "2026/2027", "Ficha", null, null, false, false, 1));
            typeof(MaterialFile).GetProperty("Enabled")!.SetValue(component, true);
            foreach (var property in typeof(MaterialFile).GetProperties(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic))
                if (property.GetCustomAttribute<InjectAttribute>() is not null) property.SetValue(component, services.GetRequiredService(property.PropertyType));
            typeof(MaterialFile).GetMethod("OnInitialized", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(component, null);
            return component;
        }
        public WorkspaceFixture(Type type)
        {
            componentType = type;
            var registrations = new ServiceCollection();
            registrations.AddSingleton<Microsoft.JSInterop.IJSRuntime>(Js);
            registrations.AddMemoryIdentitySession("https://example.test/", false);
            registrations.AddScoped(_ => new HttpClient(this, disposeHandler: false) { BaseAddress = new Uri("https://example.test/") });
            services = registrations.BuildServiceProvider();
        }
        public IdentitySession Session => services.GetRequiredService<IdentitySession>();
        public Task SignIn() => services.GetRequiredService<IdentitySession>().SignInAsync(new("teacher@example.test", "test-password"));
        public async Task<object> Open(LearningContextResponse? preferred = null)
        {
            var component = Activator.CreateInstance(componentType)!;
            foreach (var property in componentType.GetProperties(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic))
                if (property.GetCustomAttribute<InjectAttribute>() is not null)
                    property.SetValue(component, services.GetRequiredService(property.PropertyType));
            Set(component, "year", "2026/2027");
            if (preferred is not null)
            {
                var parameter = componentType.GetProperty("PreferredContext");
                Assert.NotNull(parameter);
                parameter.SetValue(component, preferred);
            }
            await Call(component, "OnInitializedAsync");
            return component;
        }
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var path = request.RequestUri!.PathAndQuery;
            var account = new AccountResponse(7, "teacher@example.test", "Professor", Role, 2);
            if (path.EndsWith("/login")) return Json(new TokenResponse("test-token", DateTime.UtcNow.AddHours(1), new string('a', 64), DateTime.UtcNow.AddDays(1), account));
            if (path.EndsWith("/logout")) return new(HttpStatusCode.NoContent);
            if (path.EndsWith("/me")) return Json(account);
            if (path.Contains("/contexts") && NoContexts) return Json(Array.Empty<LearningContextResponse>());
            if (path.Contains("/contexts")) return Json(new[] { new { courseId = 1, classId = 2, unitId = 3, className = "12 A", unitName = "ProgramaÃ§Ã£o", academicYear = "2026/2027" } });
            if (path.EndsWith("/file") && request.Method == HttpMethod.Post)
            {
                FileCreates.Add(await request.Content!.ReadAsStringAsync(cancellationToken));
                if (LoseFileResponse) throw new HttpRequestException("Lost file acknowledgement");
                return Json(new LearningMaterialResponse(1, Guid.NewGuid(), 1, 2, 3, "2026/2027", "Ficha", null, null, false, false, 2, new("ficha.pdf", "application/pdf", 8)));
            }
            if (request.Method == HttpMethod.Put)
            {
                var body = await request.Content!.ReadAsStringAsync(cancellationToken); Updates.Add(body);
                if (LoseUpdateResponse && CommitUpdateBeforeLostResponse)
                {
                    var committed = JsonSerializer.Deserialize<UpdateLessonPlanRequest>(body, new JsonSerializerOptions(JsonSerializerDefaults.Web))!;
                    Plan = Plan with { Title = committed.Title, IsPublished = committed.IsPublished!.Value, RowVersion = committed.RowVersion + 1 };
                }
                if (LoseUpdateResponse) throw new HttpRequestException("Lost update acknowledgement");
                if (UpdateStatus is { } status) return new(status);
                using var json = JsonDocument.Parse(body); var value = json.RootElement;
                Plan = Plan with { Title = value.GetProperty("title").GetString()!, IsPublished = value.GetProperty("isPublished").GetBoolean(), RowVersion = value.GetProperty("rowVersion").GetInt64() + 1 };
                return Json(Plan);
            }
            if (path.EndsWith("/archive") && request.Method == HttpMethod.Post)
            { Archives.Add(await request.Content!.ReadAsStringAsync(cancellationToken)); return Json(Plan with { IsArchived = true, RowVersion = Plan.RowVersion + 1 }); }
            if (request.Method == HttpMethod.Get && path.EndsWith("/lesson-plans/1")) return Json(Plan);
            if (path.EndsWith("/lesson-plans/documents") && request.Method == HttpMethod.Post)
            {
                Creates.Add(await request.Content!.ReadAsStringAsync(cancellationToken));
                if (LoseCreateResponse) throw new HttpRequestException("Lost document acknowledgement");
                return Json(Plan);
            }
            if (request.Method == HttpMethod.Post)
            {
                Creates.Add(await request.Content!.ReadAsStringAsync(cancellationToken));
                if (LoseCreateResponse) throw new HttpRequestException("Response lost after commit");
                // Create handlers only need the acknowledgement before reloading the list.
                using var body = JsonDocument.Parse(Creates[^1]);
                return Json(new { id = 1, clientId = body.RootElement.GetProperty("clientId").GetGuid(), title = "Aula preparada", academicYear = "2026/2027", date = "2026-11-26", rowVersion = 1 });
            }
            LastListPath = path;
            if (FailList) return new(HttpStatusCode.ServiceUnavailable);
            return Json(new { items = Array.Empty<object>(), total = 90, page = 1, pageSize = 30 });
        }
        private static HttpResponseMessage Json<T>(T body) => new(HttpStatusCode.OK) { Content = JsonContent.Create(body) };
        protected override void Dispose(bool disposing) { if (disposing) services.Dispose(); base.Dispose(disposing); }
    }
}
