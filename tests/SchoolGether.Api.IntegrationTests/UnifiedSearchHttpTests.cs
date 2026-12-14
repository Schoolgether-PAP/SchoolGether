using System.Data.Common;
using Microsoft.EntityFrameworkCore.Diagnostics;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using SchoolGether.Infrastructure.Persistence;
namespace SchoolGether.Api.IntegrationTests;

public sealed class UnifiedSearchHttpTests
{
    [Fact] public Task Context_search_all_real_years_deadlines_and_metadata_are_authorized() => VerifyAsync(null);
    internal static async Task VerifyAsync(string? connection)
    {
        var probe = new RosterQueryProbe();
        await using var factory = new IdentityFactory(mySqlConnectionString: connection, interceptors: [probe]);
        await factory.SeedAsync();
        var now = DateTimeOffset.FromUnixTimeMilliseconds(DateTimeOffset.UtcNow.ToUnixTimeMilliseconds());
        using var host = factory.WithWebHostBuilder(b => b.ConfigureServices(s => { s.RemoveAll<TimeProvider>(); s.AddSingleton<TimeProvider>(new FixedClock(now)); }));
        using var client = host.CreateClient();
        var ids = await AcademicEnrolmentTests.Setup(factory, client);
        int teacher, unit;
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<SchoolGetherDbContext>();
            teacher = await db.Users.Where(x => x.Email == "teacher-a@example.test").Select(x => x.Id).SingleAsync();
            unit = await db.ClassUnits.IgnoreQueryFilters().Where(x => x.ClassId == ids.Class).Select(x => x.UnitId).SingleAsync();
        }
        var oldClass = await AcademicEnrolmentTests.Class(client, ids.Course, unit, "Historical", "2001/2002");
        await AcademicEnrolmentTests.Class(client, ids.Course, unit, "SECRET", "1999/2000");
        foreach (var group in new[] { ids.Class, oldClass })
            await AcademicCourseTests.Read(await client.PostAsJsonAsync(AcademicAssignmentTests.Route(ids.Course, group), new { ClientId = Guid.NewGuid(), TeacherId = teacher, UnitId = unit }), HttpStatusCode.Created);
        await AcademicCourseTests.Login(client, "teacher-a@example.test");
        var zone = TimeZoneInfo.FindSystemTimeZoneById("Europe/Lisbon");
        var local = TimeZoneInfo.ConvertTime(now, zone).Date;
        var monday = DateTime.SpecifyKind(local.AddDays(-((int)local.DayOfWeek + 6) % 7), DateTimeKind.Unspecified);
        var start = TimeZoneInfo.ConvertTimeToUtc(monday, zone);
        var end = TimeZoneInfo.ConvertTimeToUtc(monday.AddDays(7), zone);
        foreach (var due in new[] { start.AddMilliseconds(-1), start, end.AddMilliseconds(-1), end, now.UtcDateTime })
        {
            var task = await Read(await client.PostAsJsonAsync("/api/v1/coursework", new { ClientId = Guid.NewGuid(), CourseId = ids.Course, ClassId = oldClass, UnitId = unit, AcademicYear = "2001/2002", Title = "Timeline", Instructions = "Private", DueAtUtc = due }), HttpStatusCode.Created);
            await Read(await client.PostAsJsonAsync($"/api/v1/coursework/{task.GetProperty("id").GetInt32()}/publish", new { RowVersion = 1 }));
        }
        var query = "/api/v1/coursework?academicYear=2026%2F2027&allYears=true&search=Historical";
        probe.Enabled = true;
        await Read(await client.GetAsync("/api/v1/coursework?academicYear=2026%2F2027&pageSize=2"));
        var singleContextQueries = probe.Commands.Count;
        Assert.Single(probe.Commands, IsRosterQuery);
        probe.Commands.Clear();
        var all = await Read(await client.GetAsync(query + "&pageSize=2&page=2"));
        probe.Enabled = false;
        Assert.Single(probe.Commands, IsRosterQuery);
        Assert.True(probe.Commands.Count <= singleContextQueries, $"All years must use a constant number of SQL queries: one context {singleContextQueries}, two contexts {probe.Commands.Count}");
        Assert.Equal(5, all.GetProperty("total").GetInt32());
        Assert.Equal(2, all.GetProperty("items").GetArrayLength());
        var metadata = all.GetProperty("search");
        Assert.Equal(new[] { "2026/2027", "2001/2002" }, metadata.GetProperty("years").EnumerateArray().Select(x => x.GetString()));
        Assert.Equal(5, metadata.GetProperty("classes")[0].GetProperty("count").GetInt32());
        Assert.Equal(5, metadata.GetProperty("summary").GetProperty("activeCount").GetInt32());
        Assert.Equal(3, (await Read(await client.GetAsync(query + "&deadline=thisWeek"))).GetProperty("total").GetInt32());
        var overdue = await Read(await client.GetAsync(query + "&deadline=overdue"));
        Assert.All(overdue.GetProperty("items").EnumerateArray(), x => Assert.True(x.GetProperty("dueAtUtc").GetDateTime() < now.UtcDateTime));
        var upcoming = await Read(await client.GetAsync(query + "&deadline=upcoming"));
        Assert.All(upcoming.GetProperty("items").EnumerateArray(), x => Assert.True(x.GetProperty("dueAtUtc").GetDateTime() >= now.UtcDateTime));
        Assert.Equal(5, overdue.GetProperty("total").GetInt32() + upcoming.GetProperty("total").GetInt32());
        Assert.Equal(HttpStatusCode.BadRequest, (await client.GetAsync(query + "&deadline=unknown")).StatusCode);
        Assert.Equal(0, (await Read(await client.GetAsync(query.Replace("&allYears=true", "")))).GetProperty("total").GetInt32());
        var contexts = await Read(await client.GetAsync("/api/v1/learning/contexts?academicYear=2026%2F2027&allYears=true"));
        Assert.Equal(2, contexts.GetArrayLength());
        await Read(await client.PostAsJsonAsync("/api/v1/learning/materials", new { ClientId = Guid.NewGuid(), CourseId = ids.Course, ClassId = oldClass, UnitId = unit, AcademicYear = "2001/2002", Title = "Map", Content = "Private material", IsPublished = true }), HttpStatusCode.Created);
        await Read(await client.PostAsJsonAsync("/api/v1/learning/lesson-plans", new { ClientId = Guid.NewGuid(), CourseId = ids.Course, ClassId = oldClass, UnitId = unit, AcademicYear = "2001/2002", Title = "Map", Date = "2001-12-01", IsPublished = true }), HttpStatusCode.Created);
        foreach (var path in new[] { "materials", "lesson-plans" })
        {
            var searchPath = $"/api/v1/learning/{path}?academicYear=2026%2F2027&allYears=true&search=Historical&classId={oldClass}&unitId={unit}&pageSize=1";
            Assert.Equal(1, (await Read(await client.GetAsync(searchPath))).GetProperty("total").GetInt32());
            Assert.Empty((await Read(await client.GetAsync(searchPath + "&page=2"))).GetProperty("items").EnumerateArray());
            Assert.Equal(0, (await Read(await client.GetAsync(searchPath.Replace("&allYears=true", "")))).GetProperty("total").GetInt32());
        }
        await AcademicCourseTests.Login(client, "student-a@example.test");
        Assert.Equal(0, (await Read(await client.GetAsync(query))).GetProperty("total").GetInt32());
        await AcademicCourseTests.Login(client, "student-b@example.test");
        Assert.Equal(0, (await Read(await client.GetAsync(query))).GetProperty("total").GetInt32());
        Assert.Empty((await Read(await client.GetAsync(query))).GetProperty("search").GetProperty("years").EnumerateArray());
    }
    static Task<JsonElement> Read(HttpResponseMessage response, HttpStatusCode expected = HttpStatusCode.OK) => AcademicCourseTests.Read(response, expected);
    static bool IsRosterQuery(string sql) => sql.Contains("academic_enrolment", StringComparison.OrdinalIgnoreCase) && sql.Contains("institution_member", StringComparison.OrdinalIgnoreCase);
    sealed class RosterQueryProbe : DbCommandInterceptor
    {
        public bool Enabled;
        public List<string> Commands { get; } = [];
        public override ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(DbCommand command, CommandEventData data, InterceptionResult<DbDataReader> result, CancellationToken ct = default)
        { if (Enabled) Commands.Add(command.CommandText); return new(result); }
    }
    sealed class FixedClock(DateTimeOffset now) : TimeProvider { public override DateTimeOffset GetUtcNow() => now; }
}
public sealed class MySqlUnifiedSearchTests
{
    [MySqlFact] public Task Unified_search_translates_all_filters_and_metadata_to_mysql() => UnifiedSearchHttpTests.VerifyAsync(Environment.GetEnvironmentVariable("SCHOOLGETHER_TEST_MYSQL"));
}
