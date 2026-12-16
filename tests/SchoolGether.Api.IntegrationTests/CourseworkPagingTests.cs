using System.Data.Common;
using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using SchoolGether.Domain.Coursework;
using SchoolGether.Infrastructure.Persistence;

namespace SchoolGether.Api.IntegrationTests;

public sealed class CourseworkPagingTests
{
    [Fact]
    public async Task Task_pages_follow_global_deadlines_before_pagination()
    {
        var probe = new QueryProbe();
        await using var factory = new IdentityFactory(interceptors: [probe]); await factory.SeedAsync();
        using var client = factory.CreateClient(); var ids = await AcademicEnrolmentTests.Setup(factory, client);
        int teacher, unit;
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<SchoolGetherDbContext>();
            teacher = await db.Users.Where(x => x.Email == "teacher-a@example.test").Select(x => x.Id).SingleAsync();
            unit = await db.ClassUnits.IgnoreQueryFilters().Where(x => x.ClassId == ids.Class).Select(x => x.UnitId).SingleAsync();
        }
        await AcademicCourseTests.Read(await client.PostAsJsonAsync(AcademicAssignmentTests.Route(ids.Course, ids.Class), new { ClientId = Guid.NewGuid(), TeacherId = teacher, UnitId = unit }), HttpStatusCode.Created);
        await AcademicCourseTests.Read(await client.PostAsJsonAsync(AcademicEnrolmentTests.Route(ids.Course, ids.Class), new { ClientId = Guid.NewGuid(), StudentId = ids.Student }), HttpStatusCode.Created);
        await AcademicCourseTests.Login(client, "teacher-a@example.test");
        Assert.Equal(HttpStatusCode.BadRequest, (await client.GetAsync("/api/v1/coursework?academicYear=2026%2F2027&orderBy=unknown")).StatusCode);
        var expected = new List<int>();
        for (var n = 0; n < 35; n++)
        {
            var task = await AcademicCourseTests.Read(await client.PostAsJsonAsync("/api/v1/coursework", new { ClientId = Guid.NewGuid(), CourseId = ids.Course, ClassId = ids.Class, UnitId = unit, AcademicYear = "2026/2027", Title = $"Tarefa {n}", Instructions = "Responda", DueAtUtc = new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc).AddDays(n) }), HttpStatusCode.Created);
            expected.Add(task.GetProperty("id").GetInt32());
            await AcademicCourseTests.Read(await client.PostAsJsonAsync($"/api/v1/coursework/{expected[^1]}/publish", new { RowVersion = 1 }));
        }
        var legacy = await AcademicCourseTests.Read(await client.GetAsync("/api/v1/coursework?academicYear=2026%2F2027&pageSize=30"));
        Assert.Equal(expected.AsEnumerable().Reverse().Take(30), legacy.GetProperty("items").EnumerateArray().Select(x => x.GetProperty("id").GetInt32()));
        var first = await AcademicCourseTests.Read(await client.GetAsync("/api/v1/coursework?academicYear=2026%2F2027&pageSize=30&orderBy=dueDate"));
        var second = await AcademicCourseTests.Read(await client.GetAsync("/api/v1/coursework?academicYear=2026%2F2027&pageSize=30&page=2&orderBy=dueDate"));
        Assert.Equal(expected, first.GetProperty("items").EnumerateArray().Concat(second.GetProperty("items").EnumerateArray()).Select(x => x.GetProperty("id").GetInt32()));
        await AcademicCourseTests.Login(client, "student-a@example.test");
        await AcademicCourseTests.Read(await client.PutAsJsonAsync($"/api/v1/coursework/{expected[0]}/submission", new { RowVersion = (long?)null, Text = "Privada" }));
        await AcademicCourseTests.Read(await client.PostAsJsonAsync($"/api/v1/coursework/{expected[0]}/submission/submit", new { RowVersion = 1, ClientId = Guid.NewGuid() }));
        probe.Enabled = true;
        var studentPage = await AcademicCourseTests.Read(await client.GetAsync("/api/v1/coursework?academicYear=2026%2F2027&pageSize=30&orderBy=dueDate"));
        Assert.Equal("submitted", studentPage.GetProperty("items")[0].GetProperty("studentStatus").GetString());
        Assert.All(studentPage.GetProperty("items").EnumerateArray().Skip(1), x => Assert.Equal(System.Text.Json.JsonValueKind.Null, x.GetProperty("studentStatus").ValueKind));
        Assert.Equal(0, probe.SubmissionsMaterialized);
        Assert.Single(probe.Commands, sql => sql.Contains("coursework_submission"));
        probe.Commands.Clear();
        await AcademicCourseTests.Read(await client.GetAsync("/api/v1/coursework?academicYear=2026%2F2027&pageSize=30&page=2"));
        Assert.Single(probe.Commands, sql => sql.Contains("coursework_submission"));
    }

    [Fact]
    public async Task Small_page_materializes_only_its_text_and_batches_active_student_authorization()
    {
        var probe = new QueryProbe();
        await using var factory = new IdentityFactory(interceptors: [probe]); await factory.SeedAsync();
        using var client = factory.CreateClient(); var ids = await AcademicEnrolmentTests.Setup(factory, client);
        int teacher, unit;
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<SchoolGetherDbContext>();
            teacher = await db.Users.Where(x => x.Email == "teacher-a@example.test").Select(x => x.Id).SingleAsync();
            unit = await db.ClassUnits.IgnoreQueryFilters().Where(x => x.ClassId == ids.Class).Select(x => x.UnitId).SingleAsync();
        }
        await AcademicCourseTests.Read(await client.PostAsJsonAsync(AcademicAssignmentTests.Route(ids.Course, ids.Class), new { ClientId = Guid.NewGuid(), TeacherId = teacher, UnitId = unit }), HttpStatusCode.Created);
        var students = new List<int>();
        for (var n = 0; n < 4; n++)
        {
            var user = await AcademicCourseTests.Read(await client.PostAsJsonAsync("/api/v1/identity/users", new { Email = $"paging{n}@example.test", Password = IdentityFactory.Password, Name = $"Aluno {n}", Role = "Student" }), HttpStatusCode.Created);
            var student = user.GetProperty("id").GetInt32(); students.Add(student);
            await AcademicCourseTests.Read(await client.PostAsJsonAsync(AcademicEnrolmentTests.Route(ids.Course, ids.Class), new { ClientId = Guid.NewGuid(), StudentId = student }), HttpStatusCode.Created);
        }
        await AcademicCourseTests.Login(client, "teacher-a@example.test"); var teacherAuth = client.DefaultRequestHeaders.Authorization;
        var task = await AcademicCourseTests.Read(await client.PostAsJsonAsync("/api/v1/coursework", new { ClientId = Guid.NewGuid(), CourseId = ids.Course, ClassId = ids.Class, UnitId = unit, AcademicYear = "2026/2027", Title = "Tarefa", Instructions = "Responda", DueAtUtc = DateTime.UtcNow.AddDays(1) }), HttpStatusCode.Created);
        var taskId = task.GetProperty("id").GetInt32();
        await AcademicCourseTests.Read(await client.PostAsJsonAsync($"/api/v1/coursework/{taskId}/publish", new { RowVersion = 1 }));
        for (var n = 0; n < 4; n++)
        {
            await AcademicCourseTests.Login(client, $"paging{n}@example.test");
            await AcademicCourseTests.Read(await client.PutAsJsonAsync($"/api/v1/coursework/{taskId}/submission", new { RowVersion = (long?)null, Text = $"Resposta {n}" }));
            await AcademicCourseTests.Read(await client.PostAsJsonAsync($"/api/v1/coursework/{taskId}/submission/submit", new { RowVersion = 1, ClientId = Guid.NewGuid() }));
        }
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<SchoolGetherDbContext>();
            await db.Database.ExecuteSqlInterpolatedAsync($"UPDATE user_account SET is_active={false} WHERE id={students[2]}");
            await db.Database.ExecuteSqlInterpolatedAsync($"UPDATE institution_member SET deleted_at={DateTime.UtcNow} WHERE user_id={students[3]}");
        }
        client.DefaultRequestHeaders.Authorization = teacherAuth; probe.Enabled = true;
        var first = await AcademicCourseTests.Read(await client.GetAsync($"/api/v1/coursework/{taskId}/submissions?pageSize=1"));
        Assert.Equal(2, first.GetProperty("total").GetInt32());
        Assert.Equal("Resposta 0", Assert.Single(first.GetProperty("items").EnumerateArray()).GetProperty("text").GetString());
        Assert.Equal(1, probe.SubmissionsMaterialized);
        Assert.Contains(probe.Commands, sql => sql.Contains("coursework_submission") && sql.Contains("LIMIT") && sql.Contains("OFFSET"));
        // A per-student loop performs four authentication/context reads per submission.
        Assert.True(probe.Commands.Count < 25, $"Expected bounded reads, received {probe.Commands.Count}.");
        probe.SubmissionsMaterialized = 0;
        var second = await AcademicCourseTests.Read(await client.GetAsync($"/api/v1/coursework/{taskId}/submissions?pageSize=1&page=2"));
        Assert.Equal("Resposta 1", Assert.Single(second.GetProperty("items").EnumerateArray()).GetProperty("text").GetString());
        Assert.Equal(1, probe.SubmissionsMaterialized);
    }

    sealed class QueryProbe : DbCommandInterceptor, IMaterializationInterceptor
    {
        public bool Enabled; public int SubmissionsMaterialized; public List<string> Commands { get; } = [];
        public object InitializedInstance(MaterializationInterceptionData data, object entity) { if (Enabled && entity is CourseworkSubmission) SubmissionsMaterialized++; return entity; }
        public override ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(DbCommand command, CommandEventData data, InterceptionResult<DbDataReader> result, CancellationToken ct = default)
        { if (Enabled) Commands.Add(command.CommandText); return new(result); }
    }
}
