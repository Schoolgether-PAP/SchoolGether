using System.Net;
using System.Net.Http.Json;
using System.Reflection;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.JSInterop;
using SchoolGether.ApiClient.Identity;
using SchoolGether.Contracts.Coursework;
using SchoolGether.Contracts.Identity;
using SchoolGether.Contracts.Learning;
using SchoolGether.Web.Coursework;
using SchoolGether.Web.Identity;

namespace SchoolGether.Web.Tests;

public sealed class CourseworkWorkspaceTests
{
    [Fact]
    public async Task Choosing_a_submission_file_prepares_a_draft_without_submitting_the_answer()
    {
        using var f = new Fixture("Student"); using var c = await f.Open();
        Set(c, "detail", f.Task); Set(c, "submission", null); Set(c, "answer", "Resposta");
        var version = await Call(c, "PrepareSubmissionFile");
        Assert.Equal(f.Submission.RowVersion, version);
        Assert.Null(Get<CourseworkSubmissionResponse>(c, "submission").SubmittedAt);
        Assert.Empty(f.SubmitKeys);
    }

    [Fact]
    public async Task Creation_loads_all_authorized_classes_independently_of_list_filters()
    {
        using var f = new Fixture("Teacher"); using var c = await f.Open(classroom: ClassScope);
        Set(c, "unitId", (int?)3);
        await Call(c, "New");
        Assert.Contains("allYears=true", f.ContextQuery);
        Assert.Equal(2, Get<LearningContextResponse[]>(c, "editorContexts").Length);
        Assert.Equal("1:2:3", Get<string>(c, "contextKey"));
        await Call(c, "ChangeEditorClass", "9");
        Assert.Equal("", Get<string>(c, "contextKey"));
        var choices = Property<LearningContextResponse[]>(c, "EditorSubjects");
        Assert.Equal(4, Assert.Single(choices).UnitId);
        await Call(c, "ChangeEditorSubject", "1:2:3");
        Assert.Equal("", Get<string>(c, "contextKey"));
        await Call(c, "ChangeEditorSubject", "1:9:4");
        Set(c, "title", "Outra turma"); Set(c, "instructions", "Responder"); Set(c, "dueLocal", "2026-12-20T23:59");
        await Call(c, "SaveTask");
        Assert.Equal(9, f.EditorTask!.ClassId); Assert.Equal(4, f.EditorTask.UnitId);
        Assert.Equal(2, Get<int?>(c, "classFilterId"));
    }

    [Fact]
    public async Task Creation_without_assignments_opens_but_cannot_submit_without_class_and_subject()
    {
        using var f = new Fixture("Teacher") { NoContexts = true }; using var c = await f.Open();
        await Call(c, "New");
        Assert.True(Get<bool>(c, "editing"));
        await Call(c, "SaveTask");
        Assert.Null(f.EditorTask);
        Assert.Contains("turma", Get<string>(c, "error"));
    }
    static readonly SchoolGether.Web.Learning.ClassroomGroup ClassScope = new(1, 2, "Informática", "12.º A", 3, "2026/2027", []);
    [Fact]
    public async Task Student_list_distinguishes_delivered_and_assessed_in_all_views()
    {
        using var f = new Fixture("Student"); using var c = await f.Open();
        Assert.Contains("orderBy=dueDate", f.LastListQuery);
        var delivered = System.Text.Json.JsonSerializer.Deserialize<CourseworkResponse>(
            System.Text.Json.JsonSerializer.Serialize(f.Task).TrimEnd('}') + ",\"StudentStatus\":\"submitted\"}")!;
        var assessed = System.Text.Json.JsonSerializer.Deserialize<CourseworkResponse>(
            System.Text.Json.JsonSerializer.Serialize(f.Task).TrimEnd('}') + ",\"StudentStatus\":\"assessed\"}")!;
        Assert.Equal("Entregue", await Call(c, "ListState", delivered));
        Assert.Equal("Avaliada", await Call(c, "ListState", assessed));
    }
    [Fact]
    public async Task Student_future_and_completed_views_use_distinct_server_criteria()
    {
        using var f = new Fixture("Student"); using var c = await f.Open();
        await Call(c,"SelectTaskView","future");
        Assert.Contains("status=pending",f.LastListQuery);
        Assert.Contains("deadline=upcoming",f.LastListQuery);
        await Call(c,"SelectTaskView","overdue");
        Assert.Contains("status=overdue",f.LastListQuery);
        Assert.DoesNotContain("deadline=upcoming",f.LastListQuery);
        await Call(c,"SelectTaskView","completed");
        Assert.Contains("status=submitted",f.LastListQuery);
    }
    [Fact]
    public async Task Unified_filters_remove_individually_and_all_years_preserves_the_query()
    {
        using var f=new Fixture("Teacher"); using var c=await f.Open(classroom:ClassScope);
        Set(c,"search","geometria"); Set(c,"status","draft");
        await Call(c,"SearchAllYears");
        Assert.Contains("allYears=true",f.LastListQuery); Assert.Contains("search=geometria",f.LastListQuery);
        await Call(c,"RemoveTaskFilter","status"); Assert.DoesNotContain("status=draft",f.LastListQuery);
        Assert.Contains("search=geometria",f.LastListQuery);
        await Call(c,"RemoveTaskFilter","class"); Assert.DoesNotContain("classId=",f.LastListQuery);
        await Call(c,"CreateFromTaskSearch"); Assert.True(Get<bool>(c,"editing")); Assert.Equal("geometria",Get<string>(c,"title"));
    }
    [Fact]
    public async Task Editor_rejects_external_details_until_the_teacher_explicitly_reloads()
    {
        using var f = new Fixture("Teacher"); using var c = await f.Open(classroom:ClassScope);
        await Call(c,"New"); Set(c,"title","Nova tarefa"); Set(c,"instructions","Responda"); Set(c,"dueLocal","2026-12-20T23:59");
        await Call(c,"SaveTask"); var saved=Get<CourseworkResponse>(c,"selected");
        var external=saved with {Title="Alterada noutro separador",RowVersion=2};
        await Call(c,"EditorUpdated",external);
        Assert.False(Property<bool>(c,"CanPublishEditor")); Assert.True(Property<bool>(c,"Dirty"));
        Assert.Equal(1,Get<CourseworkResponse>(c,"selected").RowVersion);
        await Call(c,"PublishEditor"); Assert.Equal(0,f.EditorPublishes);
        f.EditorTask=external; f.Js.Confirm=false;
        await Call(c,"ReloadEditor"); Assert.Equal("Nova tarefa",Get<string>(c,"title"));
        f.Js.Confirm=true; await Call(c,"ReloadEditor");
        Assert.Equal(external.Title,Get<string>(c,"title")); Assert.False(Property<bool>(c,"Dirty"));
        Assert.Equal(2,Get<CourseworkResponse>(c,"selected").RowVersion);
    }
    [Fact]
    public async Task Editor_file_and_scale_versions_preserve_unsaved_details_and_block_publication()
    {
        using var f = new Fixture("Teacher"); using var c = await f.Open(classroom:ClassScope);
        await Call(c,"New"); Set(c,"title","Nova tarefa"); Set(c,"instructions","Responda"); Set(c,"dueLocal","2026-12-20T23:59");
        await Call(c,"SaveTask"); var saved=Get<CourseworkResponse>(c,"selected");
        Set(c,"title","Alteração por guardar");
        await Call(c,"EditorUpdated",saved with {RowVersion=2,File=new("guia.pdf","application/pdf",100)});
        Assert.Equal("Alteração por guardar",Get<string>(c,"title"));
        Assert.True(Property<bool>(c,"EditorDetailsDirty")); Assert.False(Property<bool>(c,"CanPublishEditor"));
        Set(c,"title","Nova tarefa"); Assert.True(Property<bool>(c,"CanPublishEditor"));
        await Call(c,"AssessmentDirty","editor-scale",true); Assert.False(Property<bool>(c,"CanPublishEditor"));
        f.Js.Confirm=false; await Call(c,"CancelEdit"); Assert.True(Get<bool>(c,"editing"));
    }
    [Fact]
    public async Task Saving_a_new_draft_keeps_the_editor_open_and_clears_the_details_guard()
    {
        using var f = new Fixture("Teacher"); using var c = await f.Open(classroom:ClassScope);
        await Call(c,"New"); Set(c,"title","Nova tarefa"); Set(c,"instructions","Responda"); Set(c,"dueLocal","2026-12-20T23:59");
        await Call(c,"SaveTask");
        Assert.True(Get<bool>(c,"editing")); Assert.NotNull(Get<CourseworkResponse?>(c,"selected"));
        Assert.False(Property<bool>(c,"Dirty")); Assert.True(await c.ConfirmLeaveAsync());
        Set(c,"title","Alterada"); Assert.True(Property<bool>(c,"Dirty"));
    }
    [Fact]
    public async Task Editor_publication_blocks_unsaved_details_and_confirms_a_lost_acknowledgement()
    {
        using var f = new Fixture("Teacher"); using var c = await f.Open(classroom:ClassScope);
        await Call(c,"New"); Set(c,"title","Nova tarefa"); Set(c,"instructions","Responda"); Set(c,"dueLocal","2026-12-20T23:59");
        await Call(c,"PublishEditor"); Assert.Equal(0,f.EditorPublishes);
        await Call(c,"SaveTask"); Set(c,"title","Alterada"); await Call(c,"PublishEditor"); Assert.Equal(0,f.EditorPublishes);
        Set(c,"title","Nova tarefa"); await Call(c,"FileBlock","editor-file",true); await Call(c,"PublishEditor"); Assert.Equal(0,f.EditorPublishes);
        await Call(c,"FileBlock","editor-file",false); f.LoseEditorPublish=true; await Call(c,"PublishEditor");
        Assert.False(await c.ConfirmLeaveAsync()); Assert.Equal(1,f.EditorPublishes);
        await Call(c,"PublishEditor");
        Assert.True(Get<CourseworkResponse>(c,"selected").IsPublished); Assert.Equal(1,f.EditorPublishes);
        Assert.True(await c.ConfirmLeaveAsync());
    }
    [Fact]
    public async Task Changed_filters_restart_at_first_page_even_when_pagination_is_clicked()
    {
        using var f = new Fixture("Teacher"); using var c = await f.Open();
        Set(c,"page",3); Set(c,"search","Nova pesquisa");
        await Call(c,"Next"); Assert.Contains("page=1&",f.LastListQuery);
        Set(c,"page",3); Set(c,"status","draft");
        await Call(c,"Previous"); Assert.Contains("page=1&",f.LastListQuery);
    }
    [Fact]
    public async Task Search_and_state_preserve_class_scope_and_persist_during_paging()
    {
        using var f = new Fixture("Teacher"); using var c = await f.Open(classroom: ClassScope);
        Set(c,"search","API & HTTP"); Set(c,"status","draft"); Set(c,"page",3);
        await Call(c,"Search");
        Assert.Contains("search=API%20%26%20HTTP",f.LastListQuery);
        Assert.Contains("status=draft",f.LastListQuery); Assert.Contains("page=1",f.LastListQuery);
        Assert.Contains("classId=2",f.LastListQuery);
        await Call(c,"Next"); Assert.Contains("page=2",f.LastListQuery);
        Assert.Contains("status=draft",f.LastListQuery);
        await Call(c,"Filter",3); Assert.Contains("unitId=3",f.LastListQuery);
        Assert.Contains("search=API%20%26%20HTTP",f.LastListQuery);
    }
    [Fact]
    public async Task Class_scope_filters_the_request_and_creation_contexts_before_display()
    {
        using var f = new Fixture("Teacher"); using var c = await f.Open(classroom: ClassScope);
        Assert.Contains("classId=2", f.LastListQuery);
        Assert.Equal(2, Assert.Single(Get<LearningContextResponse[]>(c, "contexts")).ClassId);
        await Call(c, "New");
        Assert.Equal("1:2:3", Get<string>(c, "contextKey"));
    }
    [Fact]
    public async Task Return_to_class_respects_unsaved_fields_and_pending_file_operations()
    {
        using var f = new Fixture("Teacher"); using var c = await f.Open(classroom: ClassScope);
        var returned = false;
        c.GetType().GetProperty("BackToClass")!.SetValue(c, EventCallback.Factory.Create(new object(), () => returned = true));
        await Call(c, "New"); f.Js.Confirm = false;
        await Call(c, "ReturnToClass"); Assert.False(returned);
        f.Js.Confirm = true; await Call(c, "FileBlock", "task", true);
        await Call(c, "ReturnToClass"); Assert.False(returned);
        await Call(c, "FileBlock", "task", false);
        await Call(c, "ReturnToClass"); Assert.True(returned);
    }
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Activity_target_outside_first_page_is_refetched_and_missing_target_stays_closed(bool missing)
    {
        using var f = new Fixture("Student") { EmptyPage = true, MissingTask = missing };
        using var c = await f.Open(initialTask: 1);
        Assert.Equal(1, f.DetailReads);
        if (missing) { Assert.Null(Get<object?>(c, "detail")); Assert.NotNull(Get<string?>(c, "error")); }
        else { Assert.Equal(f.Task, Get<CourseworkResponse>(c, "detail")); Assert.Equal(f.Submission, Get<CourseworkSubmissionResponse>(c, "submission")); }
    }
    [Fact]
    public async Task Lost_file_response_can_be_confirmed_with_same_selection_and_operation()
    {
        using var f = new Fixture("Student"); using var parent = await f.Open();
        await Call(parent, "Open", f.Task);
        using var file = f.OpenFile();
        typeof(CourseworkFile).GetProperty("BlockingChanged")!.SetValue(file, EventCallback.Factory.Create<bool>(new object(), async value => { await Call(parent, "FileBlock", "submission", value); }));
        await Call(file, "Choose", new Microsoft.AspNetCore.Components.Forms.InputFileChangeEventArgs([new TestFile()]));
        f.LoseFileResponse = true; await Call(file, "Upload");
        Assert.True(Get<bool>(file, "uncertain")); Assert.False(await parent.ConfirmLeaveAsync());
        f.LoseFileResponse = false; await Call(file, "Upload");
        Assert.False(Get<bool>(file, "uncertain")); Assert.True(await parent.ConfirmLeaveAsync());
        Assert.Equal(2, f.FileOperations.Count);
        var key = Get<Guid>(file, "key").ToString(); Assert.All(f.FileOperations, body => Assert.Contains(key, body));
    }
    sealed class TestFile : Microsoft.AspNetCore.Components.Forms.IBrowserFile
    {
        public string Name => "resposta.pdf"; public long Size => 8; public string ContentType => "application/pdf";
        public DateTimeOffset LastModified => DateTimeOffset.UtcNow;
        public Stream OpenReadStream(long maxAllowedSize = 512000, CancellationToken cancellationToken = default) => new MemoryStream("%PDF-one"u8.ToArray());
    }
    [Fact]
    public async Task Pending_file_blocks_submit_and_leaving_the_task_until_confirmation()
    {
        using var f = new Fixture("Student"); using var component = await f.Open();
        await Call(component, "Open", f.Task);
        await Call(component, "FileBlock", "submission", true);
        Assert.True(Property<bool>(component, "Pending"));
        Assert.False(await component.ConfirmLeaveAsync());
        await Call(component, "Submit"); Assert.Empty(f.SubmitKeys);
        await Call(component, "FileBlock", "submission", false);
        Assert.True(await component.ConfirmLeaveAsync());
    }
    [Theory]
    [InlineData("Open")]
    [InlineData("SaveAnswer")]
    [InlineData("LoadSubmissions")]
    public async Task Late_response_does_not_restore_data_after_the_view_generation_is_invalidated(string operation)
    {
        using var f = new Fixture(operation == "LoadSubmissions" ? "Teacher" : "Student"); using var component = await f.Open();
        await Call(component, "Open", f.Task);
        f.Pause = true;
        var response = operation == "Open" ? Call(component, operation, f.Task) : Call(component, operation);
        await f.Entered.Task.WaitAsync(TimeSpan.FromSeconds(5));
        // Model the cleared view after its account generation has been invalidated.
        Set(component, "generation", Get<long>(component, "generation") + 1);
        Set(component, "submission", null);
        Set(component, "submissions", Array.Empty<CourseworkSubmissionResponse>());
        f.Release.SetResult(); await response;
        Assert.Null(Get<CourseworkSubmissionResponse?>(component, "submission"));
        Assert.Empty(Get<IReadOnlyList<CourseworkSubmissionResponse>>(component, "submissions"));
    }

    [Fact]
    public async Task Saving_one_feedback_preserves_the_other_edited_card_and_dirty_guard()
    {
        using var f = new Fixture("Teacher"); using var component = await f.Open();
        await Call(component, "Open", f.Task);
        await Call(component, "SetFeedback", 10, "Comentário A");
        await Call(component, "SetFeedback", 11, "Rascunho B");
        await Call(component, "SaveFeedback", f.Submissions[0]);
        var rows = Get<IReadOnlyList<CourseworkSubmissionResponse>>(component, "submissions");
        Assert.Equal("Comentário A", rows[0].Feedback);
        Assert.Equal("Rascunho B", await Call(component, "FeedbackText", rows[1]));
        Assert.True(Property<bool>(component, "Dirty"));
    }

    [Fact]
    public async Task Timeout_then_conflict_adopts_the_submission_confirmed_in_another_tab()
    {
        using var f = new Fixture("Student"); using var component = await f.Open();
        await Call(component, "Open", f.Task);
        f.LoseSubmit = true; await Call(component, "Submit");
        Assert.True(Property<bool>(component, "Pending"));
        f.LoseSubmit = false; f.Submission = f.Submission with { SubmittedAt = DateTime.UtcNow, RowVersion = 2 };
        await Call(component, "Submit");
        Assert.False(Property<bool>(component, "Pending"));
        Assert.NotNull(Get<CourseworkSubmissionResponse>(component, "submission").SubmittedAt);
        Assert.True(await component.ConfirmLeaveAsync());
        Assert.Equal(f.SubmitKeys[0], f.SubmitKeys[1]);
    }

    [Fact]
    public async Task Unavailable_task_after_timeout_can_be_explicitly_left_without_claiming_submission_failed()
    {
        using var f = new Fixture("Student"); using var component = await f.Open();
        await Call(component, "Open", f.Task);
        f.LoseSubmit = true; await Call(component, "Submit");
        f.LoseSubmit = false; f.Unavailable = true; await Call(component, "Submit");
        Assert.True(Property<bool>(component, "Pending"));
        f.Js.Confirm = false; await Call(component, "LeaveUnavailableSubmission");
        Assert.True(Property<bool>(component, "Pending"));
        f.Js.Confirm = true; await Call(component, "LeaveUnavailableSubmission");
        Assert.False(Property<bool>(component, "Pending"));
        Assert.Null(Get<CourseworkResponse?>(component, "detail"));
        Assert.True(await component.ConfirmLeaveAsync());
    }

    static T Get<T>(object target, string name) => (T)target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(target)!;
    static void Set(object target, string name, object? value) => target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(target, value);
    static T Property<T>(object target, string name) => (T)target.GetType().GetProperty(name, BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(target)!;
    static async Task<object?> Call(object target, string name, params object?[] args)
    {
        var method = target.GetType().GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.NotNull(method);
        var result = method.Invoke(target, args);
        if (result is Task task) { await task; return task.GetType().GetProperty("Result")?.GetValue(task); }
        return result;
    }

    sealed class Fixture : HttpMessageHandler
    {
        readonly ServiceProvider services; readonly string role;
        public readonly JsRuntime Js = new();
        public bool LoseSubmit, Unavailable, Pause, LoseFileResponse, EmptyPage, MissingTask;
        public int DetailReads;
        public string LastListQuery = "", ContextQuery = "";
        public bool NoContexts;
        public List<string> FileOperations { get; } = [];
        public TaskCompletionSource Entered = new(TaskCreationOptions.RunContinuationsAsynchronously), Release = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public List<Guid> SubmitKeys { get; } = [];
        public CourseworkResponse Task { get; } = new(1, Guid.NewGuid(), 1, 2, 3, "2026/2027", "Tarefa", "Instruções", DateTime.UtcNow, true, false, 2);
        public CourseworkSubmissionResponse Submission = new(10, "Resposta", null, false, null, 1);
        public CourseworkSubmissionResponse[] Submissions = [new(10, "A", DateTime.UtcNow, false, null, 2, "Aluno A"), new(11, "B", DateTime.UtcNow, false, null, 2, "Aluno B")];
        public Fixture(string role)
        {
            this.role = role; var registrations = new ServiceCollection();
            registrations.AddMemoryIdentitySession("https://example.test/", false);
            registrations.AddSingleton<IJSRuntime>(Js);
            registrations.AddScoped(_ => new HttpClient(this, false) { BaseAddress = new("https://example.test/") });
            services = registrations.BuildServiceProvider();
        }
        public async Task<CourseworkWorkspace> Open(int? initialTask = null, SchoolGether.Web.Learning.ClassroomGroup? classroom = null)
        {
            await services.GetRequiredService<IdentitySession>().SignInAsync(new("user@example.test", "test-password"));
            var component = new CourseworkWorkspace();
            component.GetType().GetProperty("InitialTaskId")!.SetValue(component, initialTask);
            component.GetType().GetProperty("InitialAcademicYear")!.SetValue(component, "2026/2027");
            if (classroom is not null)
            {
                var property = component.GetType().GetProperty("PreferredClass"); Assert.NotNull(property);
                property.SetValue(component, classroom);
            }
            foreach (var p in component.GetType().GetProperties(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic))
                if (p.GetCustomAttribute<InjectAttribute>() is not null) p.SetValue(component, services.GetRequiredService(p.PropertyType));
            await Call(component, "OnInitializedAsync"); return component;
        }
        public CourseworkFile OpenFile()
        {
            var file = new CourseworkFile();
            foreach (var p in typeof(CourseworkFile).GetProperties(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic))
                if (p.GetCustomAttribute<InjectAttribute>() is not null) p.SetValue(file, services.GetRequiredService(p.PropertyType));
            foreach (var pair in new Dictionary<string, object> { ["TaskId"] = Task.Id, ["Submission"] = true, ["Version"] = Submission.RowVersion, ["Enabled"] = true, ["CanUpload"] = true }) typeof(CourseworkFile).GetProperty(pair.Key)!.SetValue(file, pair.Value);
            typeof(CourseworkFile).GetMethod("OnInitialized", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(file, null);
            return file;
        }
        public CourseworkResponse? EditorTask; public bool LoseEditorPublish; public int EditorPublishes;
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            var path = request.RequestUri!.AbsolutePath;
            if (Pause && (path.EndsWith("/submission") || path.EndsWith("/submissions"))) { Entered.SetResult(); await Release.Task; }
            var account = new AccountResponse(10, "user@example.test", "Pessoa", role, 2);
            if (path.EndsWith("/login")) return Json(new TokenResponse("token", DateTime.UtcNow.AddHours(1), new string('a',64), DateTime.UtcNow.AddDays(1), account));
            if (path.EndsWith("/me")) return Json(account);
            if (path.EndsWith("/submission/file"))
            {
                FileOperations.Add(await request.Content!.ReadAsStringAsync(ct));
                if (LoseFileResponse) throw new HttpRequestException("Lost file acknowledgement");
                return Json(Submission with { RowVersion = Submission.RowVersion + 1, File = new("resposta.pdf", "application/pdf", 8) });
            }
            if (path.EndsWith("/contexts")) { ContextQuery = request.RequestUri.Query; return Json(NoContexts ? Array.Empty<LearningContextResponse>() : new LearningContextResponse[] { new(1,"Informática",2,"12.º A",3,"Programação",3,"2026/2027"), new(1,"Informática",9,"12.º B",4,"Bases de dados",3,"2026/2027") }); }
            if (path.EndsWith("/coursework") && request.Method==HttpMethod.Post)
            {
                var r=(await request.Content!.ReadFromJsonAsync<CreateCourseworkRequest>(ct))!;
                EditorTask=new(1,r.ClientId,r.CourseId,r.ClassId,r.UnitId,r.AcademicYear,r.Title,r.Instructions,r.DueAtUtc,false,false,1);
                return Json(EditorTask);
            }
            if(path.EndsWith("/coursework/1/publish") && EditorTask is not null)
            {
                EditorPublishes++; EditorTask=EditorTask with {IsPublished=true,RowVersion=EditorTask.RowVersion+1};
                if(LoseEditorPublish)throw new HttpRequestException("Lost publication acknowledgement");
                return Json(EditorTask);
            }
            if (path.EndsWith("/coursework")) { LastListQuery=request.RequestUri.Query; return Json(new CourseworkPageResponse(EmptyPage ? [] : [Task], EmptyPage ? 0 : 1, 1, 30)); }
            if (path.EndsWith("/coursework/1")) { DetailReads++; return MissingTask ? new(HttpStatusCode.NotFound) : Json(EditorTask ?? Task); }
            if (path.EndsWith("/submissions")) return Json(new CourseworkSubmissionPageResponse(Submissions, 2, 1, 30));
            if (path.EndsWith("/feedback")) { var body = (await request.Content!.ReadFromJsonAsync<CourseworkFeedbackRequest>(ct))!; Submissions[0] = Submissions[0] with { Feedback = body.Text, RowVersion = 3 }; return Json(Submissions[0]); }
            if (path.EndsWith("/submission/submit"))
            {
                SubmitKeys.Add((await request.Content!.ReadFromJsonAsync<SubmitCourseworkRequest>(ct))!.ClientId);
                if (LoseSubmit) throw new HttpRequestException("Lost response");
                return new(Unavailable ? HttpStatusCode.NotFound : HttpStatusCode.Conflict);
            }
            if (path.EndsWith("/submission")) return Unavailable ? new(HttpStatusCode.NotFound) : Json(Submission);
            throw new InvalidOperationException(path);
        }
        static HttpResponseMessage Json<T>(T body) => new(HttpStatusCode.OK) { Content = JsonContent.Create(body) };
        protected override void Dispose(bool disposing) { if (disposing) services.Dispose(); base.Dispose(disposing); }
    }
    sealed class JsRuntime : IJSRuntime
    {
        public bool Confirm = true;
        public ValueTask<T> InvokeAsync<T>(string identifier, object?[]? args) => new((T)(identifier == "confirm" ? (object)Confirm : identifier == "courseworkTime.toUtc" ? "2026-12-20T23:59:00Z" : identifier == "courseworkTime.toLocal" ? "2026-12-20T23:59" : "UTC"));
        public ValueTask<T> InvokeAsync<T>(string identifier, CancellationToken ct, object?[]? args) => InvokeAsync<T>(identifier, args);
    }
}
