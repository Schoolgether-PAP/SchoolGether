using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SchoolGether.Infrastructure.Persistence;

namespace SchoolGether.Api.IntegrationTests;

public sealed class CourseworkFlowHttpTests
{
    [Fact]
    public Task Published_work_is_context_scoped_submission_is_immutable_and_feedback_private() => VerifyAsync(null);

    internal static async Task VerifyAsync(string? connection)
    {
        await using var factory = new IdentityFactory(mySqlConnectionString: connection); await factory.SeedAsync(); using var client = factory.CreateClient();
        var ids = await AcademicEnrolmentTests.Setup(factory, client);
        int teacher, unit;
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<SchoolGetherDbContext>();
            teacher = await db.Users.Where(x => x.Email == "teacher-a@example.test").Select(x => x.Id).SingleAsync();
            unit = await db.ClassUnits.IgnoreQueryFilters().Where(x => x.ClassId == ids.Class).Select(x => x.UnitId).SingleAsync();
        }
        var enrolment = await AcademicCourseTests.Read(await client.PostAsJsonAsync(AcademicEnrolmentTests.Route(ids.Course, ids.Class), new { ClientId = Guid.NewGuid(), StudentId = ids.Student }), HttpStatusCode.Created);
        await AcademicCourseTests.Read(await client.PostAsJsonAsync(AcademicAssignmentTests.Route(ids.Course, ids.Class), new { ClientId = Guid.NewGuid(), TeacherId = teacher, UnitId = unit }), HttpStatusCode.Created);
        await AcademicCourseTests.Login(client, "teacher-a@example.test"); var teacherAuth = client.DefaultRequestHeaders.Authorization;
        var create = new { ClientId = Guid.NewGuid(), CourseId = ids.Course, ClassId = ids.Class, UnitId = unit, AcademicYear = "2026/2027", Title = "Exercício", Instructions = "Responda", DueAtUtc = new DateTime(2020, 1, 1, 0, 0, 0, DateTimeKind.Utc) };
        var created = await AcademicCourseTests.Read(await client.PostAsJsonAsync("/api/v1/coursework", create), HttpStatusCode.Created);
        var taskId = created.GetProperty("id").GetInt32();
        Assert.Equal(taskId, (await AcademicCourseTests.Read(await client.PostAsJsonAsync("/api/v1/coursework", create), HttpStatusCode.Created)).GetProperty("id").GetInt32());
        await AcademicCourseTests.Login(client, "student-a@example.test"); var studentAuth = client.DefaultRequestHeaders.Authorization;
        Assert.Empty((await AcademicCourseTests.Read(await client.GetAsync("/api/v1/coursework?academicYear=2026%2F2027"))).GetProperty("items").EnumerateArray());
        client.DefaultRequestHeaders.Authorization = teacherAuth;
        await AcademicCourseTests.Read(await client.PostAsJsonAsync($"/api/v1/coursework/{taskId}/publish", new { RowVersion = 1 }));
        client.DefaultRequestHeaders.Authorization = studentAuth;
        Assert.Single((await AcademicCourseTests.Read(await client.GetAsync("/api/v1/coursework?academicYear=2026%2F2027"))).GetProperty("items").EnumerateArray());
        var saved = await AcademicCourseTests.Read(await client.PutAsJsonAsync($"/api/v1/coursework/{taskId}/submission", new { RowVersion = (long?)null, Text = "Resposta privada" }));
        var key = Guid.NewGuid();
        var submitted = await AcademicCourseTests.Read(await client.PostAsJsonAsync($"/api/v1/coursework/{taskId}/submission/submit", new { RowVersion = saved.GetProperty("rowVersion").GetInt64(), ClientId = key }));
        Assert.True(submitted.GetProperty("isLate").GetBoolean());
        var delivered = await AcademicCourseTests.Read(await client.GetAsync("/api/v1/coursework?academicYear=2026%2F2027&status=submitted"));
        Assert.Equal("submitted", delivered.GetProperty("items")[0].GetProperty("studentStatus").GetString());
        await AcademicCourseTests.Read(await client.PostAsJsonAsync($"/api/v1/coursework/{taskId}/submission/submit", new { RowVersion = saved.GetProperty("rowVersion").GetInt64(), ClientId = key }));
        Assert.Equal(HttpStatusCode.Conflict, (await client.PutAsJsonAsync($"/api/v1/coursework/{taskId}/submission", new { RowVersion = submitted.GetProperty("rowVersion").GetInt64(), Text = "Alterada" })).StatusCode);
        client.DefaultRequestHeaders.Authorization = teacherAuth;
        var submissions = await AcademicCourseTests.Read(await client.GetAsync($"/api/v1/coursework/{taskId}/submissions"));
        Assert.Single(submissions.GetProperty("items").EnumerateArray());
        Assert.False(string.IsNullOrWhiteSpace(submissions.GetProperty("items")[0].GetProperty("studentName").GetString()));
        await AcademicCourseTests.Read(await client.PutAsJsonAsync($"/api/v1/coursework/{taskId}/submissions/{ids.Student}/feedback", new { RowVersion = submitted.GetProperty("rowVersion").GetInt64(), Text = "Comentário privado" }));
        client.DefaultRequestHeaders.Authorization = studentAuth;
        Assert.Equal("Comentário privado", (await AcademicCourseTests.Read(await client.GetAsync($"/api/v1/coursework/{taskId}/submission"))).GetProperty("feedback").GetString());
        var assessed = await AcademicCourseTests.Read(await client.GetAsync("/api/v1/coursework?academicYear=2026%2F2027&status=submitted"));
        Assert.Equal("assessed", assessed.GetProperty("items")[0].GetProperty("studentStatus").GetString());
        await AcademicCourseTests.Login(client, "student-b@example.test");
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync($"/api/v1/coursework/{taskId}/submission")).StatusCode);
        await AcademicCourseTests.Login(client, "admin-a@example.test");
        await AcademicCourseTests.Read(await client.PostAsJsonAsync($"{AcademicEnrolmentTests.Route(ids.Course, ids.Class)}/{enrolment.GetProperty("id").GetInt32()}/cancel", new { RowVersion = 1 }));
        client.DefaultRequestHeaders.Authorization = studentAuth;
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync($"/api/v1/coursework/{taskId}/submission")).StatusCode);
    }
}
