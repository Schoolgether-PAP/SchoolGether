using System.Net;
using System.Net.Http.Json;
using SchoolGether.ApiClient.Academic;
using SchoolGether.ApiClient.Identity;
using SchoolGether.Contracts.Academic;
using SchoolGether.Contracts.Identity;
using SchoolGether.Web.Academic;

namespace SchoolGether.Web.Tests;

public sealed class AcademicClassEditorValidationTests
{
    [Fact]
    public async Task Nonconsecutive_academic_year_identifies_its_field_and_never_submits()
    {
        using var server = new Server(); using var http = new HttpClient(server) { BaseAddress = new("https://example.test/") };
        var session = new IdentitySession(new IdentityApiClient(http), new MemoryRefreshTokenStore(), TimeProvider.System);
        await session.SignInAsync(new("admin@example.test", "password"));
        using var editor = new AcademicClassEditor();
        typeof(AcademicClassEditor).GetProperty("Course")!.SetValue(editor, new CourseResponse(7, 2, Guid.NewGuid(), "COM", "Comunicação", null, true, 1, DateTime.UtcNow, null));
        ExistingEditorAccountGuardTests.Set(editor, "Session", session);
        ExistingEditorAccountGuardTests.Set(editor, "Api", new AcademicClassApiClient(http, session));
        await ExistingEditorAccountGuardTests.Call(editor, "OnInitialized");
        ExistingEditorAccountGuardTests.Set(editor, "code", "12");
        ExistingEditorAccountGuardTests.Set(editor, "name", "12 Informática");
        ExistingEditorAccountGuardTests.Set(editor, "studyYear", 12);
        ExistingEditorAccountGuardTests.Set(editor, "academicYear", "2024/2027");
        var selected = (Dictionary<int, AcademicClassUnitResponse>)ExistingEditorAccountGuardTests.Get(editor, "selected")!;
        foreach (var id in new[] { 1, 2, 3 }) selected.Add(id, new(id, "D" + id, "Disciplina", 12, true));

        await ExistingEditorAccountGuardTests.Call(editor, "SaveAsync");

        Assert.Equal(0, server.Creates);
        Assert.Equal("academicYear", ExistingEditorAccountGuardTests.Get(editor, "invalidField"));
        Assert.Contains("consecutivos", (string)ExistingEditorAccountGuardTests.Get(editor, "Error")!);
    }

    private sealed class Server : HttpMessageHandler
    {
        public int Creates;
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            if (request.RequestUri!.AbsolutePath.EndsWith("/me")) return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = JsonContent.Create(new AccountResponse(1, "admin@example.test", "Admin", "InstitutionAdmin", 2)) });
            if (request.RequestUri!.AbsolutePath.EndsWith("/login")) return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = JsonContent.Create(new TokenResponse("access", DateTime.UtcNow.AddMinutes(10), "refresh", DateTime.UtcNow.AddDays(1), new AccountResponse(1, "admin@example.test", "Admin", "InstitutionAdmin", 2))) });
            Creates++; return Task.FromResult(new HttpResponseMessage(HttpStatusCode.InternalServerError));
        }
    }
}
