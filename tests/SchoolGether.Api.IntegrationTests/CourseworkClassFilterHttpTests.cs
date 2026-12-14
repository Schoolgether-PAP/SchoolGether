using System.Data.Common;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using SchoolGether.Domain.Coursework;
using SchoolGether.Infrastructure.Persistence;

namespace SchoolGether.Api.IntegrationTests;

public sealed class CourseworkClassFilterHttpTests
{
    [Fact]
    public Task Class_filter_scopes_teacher_and_student_totals_before_sql_paging() => VerifyAsync(null);

    internal static async Task VerifyAsync(string? connection)
    {
        var probe = new TaskQueryProbe();
        await using var factory = new IdentityFactory(mySqlConnectionString: connection, interceptors: [probe]);
        await factory.SeedAsync();
        using var client = factory.CreateClient();
        var ids = await AcademicEnrolmentTests.Setup(factory, client);
        int teacher, unit;
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<SchoolGetherDbContext>();
            teacher = await db.Users.Where(x => x.Email == "teacher-a@example.test").Select(x => x.Id).SingleAsync();
            unit = await db.ClassUnits.IgnoreQueryFilters().Where(x => x.ClassId == ids.Class).Select(x => x.UnitId).SingleAsync();
        }
        var secondClass = await AcademicEnrolmentTests.Class(client, ids.Course, unit, "B");
        var inaccessibleClass = await AcademicEnrolmentTests.Class(client, ids.Course, unit, "C");
        foreach (var classId in new[] { ids.Class, secondClass })
            await AcademicCourseTests.Read(await client.PostAsJsonAsync(AcademicAssignmentTests.Route(ids.Course, classId), new { ClientId = Guid.NewGuid(), TeacherId = teacher, UnitId = unit }), HttpStatusCode.Created);
        await AcademicCourseTests.Read(await client.PostAsJsonAsync(AcademicEnrolmentTests.Route(ids.Course, ids.Class), new { ClientId = Guid.NewGuid(), StudentId = ids.Student }), HttpStatusCode.Created);
        await AcademicCourseTests.Login(client, "teacher-a@example.test");
        var firstIds = new List<int>();
        for (var n = 0; n < 32; n++)
        {
            firstIds.Add(await CreateTask(client, ids.Course, ids.Class, unit, true));
            if (n < 6) await CreateTask(client, ids.Course, secondClass, unit, true);
        }
        var draftId = await CreateTask(client, ids.Course, ids.Class, unit, false);
        var teacherIds = firstIds.Append(draftId).OrderDescending().ToArray();
        probe.Enabled = true;
        var first = await ReadPage(client, ids.Class);
        AssertPage(first, 33, ids.Class, teacherIds.Take(30));
        Assert.Equal(30, probe.MaterializedTasks);
        Assert.Contains(probe.Commands, sql => sql.Contains("coursework_task") && sql.Contains("LIMIT") && sql.Contains("OFFSET"));
        var context = first.GetProperty("search").GetProperty("contexts")[0];
        var contextSearch = await ReadAsync(client, "/api/v1/coursework?academicYear=2026%2F2027&pageSize=1&search=" + Uri.EscapeDataString(context.GetProperty("unitName").GetString()!));
        Assert.Equal(39, contextSearch.GetProperty("total").GetInt32());
        Assert.Single(contextSearch.GetProperty("items").EnumerateArray());
        Assert.Equal(39, contextSearch.GetProperty("search").GetProperty("subjects")[0].GetProperty("count").GetInt32());
        Assert.Equal(1, contextSearch.GetProperty("search").GetProperty("summary").GetProperty("draftCount").GetInt32());
        Assert.Equal(38, contextSearch.GetProperty("search").GetProperty("summary").GetProperty("activeCount").GetInt32());
        probe.Enabled = false;
        AssertPage(await ReadPage(client, ids.Class, 2), 33, ids.Class, teacherIds.Skip(30));
        AssertPage(await ReadPage(client, ids.Class, unitId: unit), 33, ids.Class, teacherIds.Take(30));
        AssertEmpty(await ReadPage(client, ids.Class, unitId: int.MaxValue));
        Assert.Equal(39, (await ReadPage(client, null)).GetProperty("total").GetInt32());
        AssertEmpty(await ReadPage(client, inaccessibleClass));
        AssertEmpty(await ReadPage(client, int.MaxValue));
        AssertEmpty(await AcademicCourseTests.Read(await client.GetAsync($"/api/v1/coursework?academicYear=2027%2F2028&classId={ids.Class}")));

        var rootQuery = $"/api/v1/coursework?academicYear=2026%2F2027&classId={ids.Class}";
        Assert.Equal(1, (await ReadAsync(client, rootQuery + "&status=draft")).GetProperty("total").GetInt32());
        Assert.Equal(32, (await ReadAsync(client, rootQuery + "&status=published&search=Tarefa&page=2")).GetProperty("total").GetInt32());
        Assert.Equal(2, (await ReadAsync(client, rootQuery + "&status=published&page=2")).GetProperty("items").GetArrayLength());
        AssertEmpty(await ReadAsync(client, rootQuery + "&search=Inexistente"));
        AssertEmpty(await ReadAsync(client, rootQuery + "&search=%25")); // percent is a literal title character
        Assert.Equal(HttpStatusCode.BadRequest, (await client.GetAsync(rootQuery + "&status=pending")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await client.GetAsync(rootQuery + "&status=unknown")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await client.GetAsync(rootQuery + "&search=" + new string('a',201))).StatusCode);

        await AcademicCourseTests.Read(await client.PutAsJsonAsync($"/api/v1/coursework/{firstIds[0]}", new { RowVersion = 2, Title = "Pesquisa 100%_ &", Instructions = "Responda", DueAtUtc = DateTime.UtcNow.AddDays(1) }));
        var literalMatch = await ReadAsync(client, rootQuery + "&status=published&search=" + Uri.EscapeDataString("100%_ &"));
        Assert.Equal(1,literalMatch.GetProperty("total").GetInt32());
        Assert.Equal(firstIds[0],literalMatch.GetProperty("items")[0].GetProperty("id").GetInt32());
        await AcademicCourseTests.Read(await client.PutAsJsonAsync($"/api/v1/coursework/{firstIds[1]}", new { RowVersion = 2, Title = "Tarefa vencida", Instructions = "Responda", DueAtUtc = DateTime.UtcNow.AddDays(-1) }));

        await AcademicCourseTests.Login(client, "student-a@example.test");
        var publishedIds = firstIds.OrderDescending().ToArray();
        probe.Commands.Clear(); probe.Enabled = true;
        AssertPage(await ReadPage(client, ids.Class), 32, ids.Class, publishedIds.Take(30));
        probe.Enabled = false;
        Assert.DoesNotContain(probe.Commands, sql => sql.Contains("academic_enrolment", StringComparison.OrdinalIgnoreCase) && sql.Contains("institution_member", StringComparison.OrdinalIgnoreCase));
        AssertPage(await ReadPage(client, ids.Class, 2), 32, ids.Class, publishedIds.Skip(30));
        Assert.Equal(32, (await ReadPage(client, null)).GetProperty("total").GetInt32());
        AssertEmpty(await ReadPage(client, secondClass));

        Assert.Equal(32, (await ReadAsync(client, rootQuery + "&status=pending")).GetProperty("total").GetInt32());
        Assert.Equal(1,(await ReadAsync(client, rootQuery + "&status=overdue")).GetProperty("total").GetInt32());
        AssertEmpty(await ReadAsync(client, rootQuery + "&status=submitted"));
        Assert.Equal(HttpStatusCode.BadRequest, (await client.GetAsync(rootQuery + "&status=draft")).StatusCode);
        var answer = await AcademicCourseTests.Read(await client.PutAsJsonAsync($"/api/v1/coursework/{firstIds[0]}/submission", new { Text = "Resposta em rascunho" }));
        Assert.Equal(32, (await ReadAsync(client, rootQuery + "&status=pending")).GetProperty("total").GetInt32());
        await AcademicCourseTests.Read(await client.PostAsJsonAsync($"/api/v1/coursework/{firstIds[0]}/submission/submit", new { RowVersion = answer.GetProperty("rowVersion").GetInt64(), ClientId = Guid.NewGuid() }));
        Assert.Equal(31, (await ReadAsync(client, rootQuery + "&status=pending")).GetProperty("total").GetInt32());
        Assert.Equal(firstIds[0], (await ReadAsync(client, rootQuery + "&status=submitted")).GetProperty("items")[0].GetProperty("id").GetInt32());

        await AcademicCourseTests.Login(client, "admin-b@example.test");
        var otherCourse = await AcademicCourseUnitTests.Course(client);
        var otherUnit = await AcademicClassTests.Unit(client, otherCourse, "OTHER");
        var otherClass = await AcademicEnrolmentTests.Class(client, otherCourse, otherUnit, "OTHER");
        foreach (var email in new[] { "teacher-a@example.test", "student-a@example.test" })
        {
            await AcademicCourseTests.Login(client, email);
            AssertEmpty(await ReadPage(client, otherClass));
        }
        await AcademicCourseTests.Login(client, "student-b@example.test");
        AssertEmpty(await ReadPage(client, ids.Class));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public async Task Nonpositive_class_id_returns_bad_request(int classId)
    {
        await using var factory = new IdentityFactory();
        await factory.SeedAsync();
        using var client = factory.CreateClient();
        await AcademicCourseTests.Login(client, "teacher-a@example.test");
        Assert.Equal(HttpStatusCode.BadRequest, (await client.GetAsync($"/api/v1/coursework?academicYear=2026%2F2027&classId={classId}")).StatusCode);
    }

    static Task<JsonElement> ReadPage(HttpClient client, int? classId, int page = 1, int? unitId = null) =>
        ReadAsync(client, $"/api/v1/coursework?academicYear=2026%2F2027&page={page}&pageSize=30" + (classId is int id ? $"&classId={id}" : "") + (unitId is int unit ? $"&unitId={unit}" : ""));
    static async Task<JsonElement> ReadAsync(HttpClient client, string path) => await AcademicCourseTests.Read(await client.GetAsync(path));
    static void AssertEmpty(JsonElement page) { Assert.Equal(0, page.GetProperty("total").GetInt32()); Assert.Empty(page.GetProperty("items").EnumerateArray()); }
    static void AssertPage(JsonElement page, int total, int classId, IEnumerable<int> expectedIds)
    {
        Assert.Equal(total, page.GetProperty("total").GetInt32());
        var items = page.GetProperty("items").EnumerateArray().ToArray();
        Assert.Equal(expectedIds, items.Select(x => x.GetProperty("id").GetInt32()));
        Assert.All(items, x => Assert.Equal(classId, x.GetProperty("classId").GetInt32()));
    }
    static async Task<int> CreateTask(HttpClient client, int course, int classId, int unit, bool published)
    {
        var task = await AcademicCourseTests.Read(await client.PostAsJsonAsync("/api/v1/coursework", new { ClientId = Guid.NewGuid(), CourseId = course, ClassId = classId, UnitId = unit, AcademicYear = "2026/2027", Title = "Tarefa", Instructions = "Responda", DueAtUtc = DateTime.UtcNow.AddDays(1) }), HttpStatusCode.Created);
        var id = task.GetProperty("id").GetInt32();
        if (published) await AcademicCourseTests.Read(await client.PostAsJsonAsync($"/api/v1/coursework/{id}/publish", new { RowVersion = 1 }));
        return id;
    }
    sealed class TaskQueryProbe : DbCommandInterceptor, IMaterializationInterceptor
    {
        public bool Enabled;
        public int MaterializedTasks;
        public List<string> Commands { get; } = [];
        public object InitializedInstance(MaterializationInterceptionData data, object entity) { if (Enabled && entity is CourseworkTask) MaterializedTasks++; return entity; }
        public override ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(DbCommand command, CommandEventData data, InterceptionResult<DbDataReader> result, CancellationToken ct = default)
        { if (Enabled) Commands.Add(command.CommandText); return new(result); }
    }
}
