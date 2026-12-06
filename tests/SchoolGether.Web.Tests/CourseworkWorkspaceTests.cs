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
        public bool LoseSubmit, Unavailable, Pause;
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
        public async Task<CourseworkWorkspace> Open()
        {
            await services.GetRequiredService<IdentitySession>().SignInAsync(new("user@example.test", "test-password"));
            var component = new CourseworkWorkspace();
            foreach (var p in component.GetType().GetProperties(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic))
                if (p.GetCustomAttribute<InjectAttribute>() is not null) p.SetValue(component, services.GetRequiredService(p.PropertyType));
            await Call(component, "OnInitializedAsync"); return component;
        }
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            var path = request.RequestUri!.AbsolutePath;
            if (Pause && (path.EndsWith("/submission") || path.EndsWith("/submissions"))) { Entered.SetResult(); await Release.Task; }
            var account = new AccountResponse(10, "user@example.test", "Pessoa", role, 2);
            if (path.EndsWith("/login")) return Json(new TokenResponse("token", DateTime.UtcNow.AddHours(1), new string('a',64), DateTime.UtcNow.AddDays(1), account));
            if (path.EndsWith("/me")) return Json(account);
            if (path.EndsWith("/contexts")) return Json(Array.Empty<LearningContextResponse>());
            if (path.EndsWith("/coursework")) return Json(new CourseworkPageResponse([Task], 1, 1, 30));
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
        public ValueTask<T> InvokeAsync<T>(string identifier, object?[]? args) => new((T)(identifier == "confirm" ? (object)Confirm : "UTC"));
        public ValueTask<T> InvokeAsync<T>(string identifier, CancellationToken ct, object?[]? args) => InvokeAsync<T>(identifier, args);
    }
}
