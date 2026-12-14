using System.Net;
using System.Data.Common;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using SchoolGether.Infrastructure.Persistence;

namespace SchoolGether.Api.IntegrationTests;

public sealed class CourseworkActivityTests
{
    const string Activity = "/api/v1/coursework/activity?academicYear=2026%2F2027";

    [Fact]
    public Task Summary_counts_full_authorized_set_limits_rows_and_tracks_assessment_and_enrolment() => VerifyAsync(null);

    internal static async Task VerifyAsync(string? connection)
    {
        var probe = new ActivityQueryProbe();
        await using var factory = new IdentityFactory(mySqlConnectionString: connection, interceptors: [probe]);
        await factory.SeedAsync();
        // MySQL datetime(6) has lower precision than .NET ticks. Use a portable fixed instant.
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
        var enrolment = await AcademicCourseTests.Read(await client.PostAsJsonAsync(AcademicEnrolmentTests.Route(ids.Course, ids.Class), new { ClientId = Guid.NewGuid(), StudentId = ids.Student }), HttpStatusCode.Created);
        await AcademicCourseTests.Read(await client.PostAsJsonAsync(AcademicAssignmentTests.Route(ids.Course, ids.Class), new { ClientId = Guid.NewGuid(), TeacherId = teacher, UnitId = unit }), HttpStatusCode.Created);
        await AcademicCourseTests.Login(client, "teacher-a@example.test");
        var teacherAuth = client.DefaultRequestHeaders.Authorization;
        var taskIds = new List<int>();
        async Task<int> Create(string title, DateTime due, bool publish = true, bool scale = false)
        {
            var created = await AcademicCourseTests.Read(await client.PostAsJsonAsync("/api/v1/coursework", new { ClientId = Guid.NewGuid(), CourseId = ids.Course, ClassId = ids.Class, UnitId = unit, AcademicYear = "2026/2027", Title = title, Instructions = "Enunciado privado", DueAtUtc = due }), HttpStatusCode.Created);
            var id = created.GetProperty("id").GetInt32();
            if (scale) await AcademicCourseTests.Read(await client.PutAsJsonAsync($"/api/v1/coursework/{id}/assessment-scale", new { RowVersion = 1, Scale = new { Kind = "Numeric", Name = "Valores", Minimum = 0m, Maximum = 20m, DecimalPlaces = 0 } }));
            if (publish) await AcademicCourseTests.Read(await client.PostAsJsonAsync($"/api/v1/coursework/{id}/publish", new { RowVersion = scale ? 2 : 1 }));
            return id;
        }
        // Eight published pendings, one exactly due now, one teacher draft and one archived.
        for (var i = 0; i < 8; i++) taskIds.Add(await Create($"Pendente {i}", now.UtcDateTime.AddDays(i - 1)));
        await Create("Rascunho docente", now.UtcDateTime, false);
        var archived = await Create("Arquivada", now.UtcDateTime);
        await AcademicCourseTests.Read(await client.PostAsJsonAsync($"/api/v1/coursework/{archived}/archive", new { RowVersion = 2 }));
        var graded = await Create("Avaliada", now.UtcDateTime.AddDays(-2), scale: true);
        var review = await Create("Por avaliar", now.UtcDateTime.AddDays(-3), scale: true);
        await AcademicCourseTests.Login(client, "student-a@example.test");
        var studentAuth = client.DefaultRequestHeaders.Authorization;
        await AcademicCourseTests.Read(await client.PutAsJsonAsync($"/api/v1/coursework/{taskIds[0]}/submission", new { RowVersion = (long?)null, Text = "Rascunho privado" }));
        foreach (var id in new[] { graded, review })
        {
            await AcademicCourseTests.Read(await client.PutAsJsonAsync($"/api/v1/coursework/{id}/submission", new { RowVersion = (long?)null, Text = "Resposta privada" }));
            await AcademicCourseTests.Read(await client.PostAsJsonAsync($"/api/v1/coursework/{id}/submission/submit", new { RowVersion = 1, ClientId = Guid.NewGuid() }));
        }
        client.DefaultRequestHeaders.Authorization = teacherAuth;
        await AcademicCourseTests.Read(await client.PutAsJsonAsync($"/api/v1/coursework/{graded}/submissions/{ids.Student}/assessment", new { RowVersion = 2, Number = 0m }));
        probe.Enabled = true;
        var teacherSummary = await AcademicCourseTests.Read(await client.GetAsync(Activity));
        var teacherCommands = probe.Commands.ToArray(); probe.Commands.Clear();
        Assert.Equal(6, teacherSummary.GetProperty("pendingCount").GetInt32());
        Assert.Equal(1, teacherSummary.GetProperty("reviewCount").GetInt32());
        Assert.Equal(review, teacherSummary.GetProperty("reviews")[0].GetProperty("taskId").GetInt32());
        Assert.Equal(1, teacherSummary.GetProperty("reviews")[0].GetProperty("pendingReviews").GetInt32());
        client.DefaultRequestHeaders.Authorization = studentAuth;
        var summary = await AcademicCourseTests.Read(await client.GetAsync(Activity));
        probe.Enabled = false;
        foreach (var sql in teacherCommands.Concat(probe.Commands).Where(x => x.Contains("coursework_", StringComparison.OrdinalIgnoreCase)))
        {
            Assert.DoesNotContain("\"instructions\"", sql, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("\"text\"", sql, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("`instructions`", sql, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("`text`", sql, StringComparison.OrdinalIgnoreCase);
        }
        Assert.Equal(2, teacherCommands.Count(x => x.Contains("coursework_") && x.Contains("LIMIT")));
        Assert.Equal(2, probe.Commands.Count(x => x.Contains("coursework_") && x.Contains("LIMIT")));
        Assert.True(teacherCommands.Length < 30, $"Expected bounded reads, received {teacherCommands.Length}");
        Assert.Equal(8, summary.GetProperty("pendingCount").GetInt32());
        Assert.Equal(1, summary.GetProperty("overdueCount").GetInt32());
        Assert.Equal(6, summary.GetProperty("pending").GetArrayLength());
        Assert.Equal(taskIds.Take(6), summary.GetProperty("pending").EnumerateArray().Select(x => x.GetProperty("taskId").GetInt32()));
        Assert.True(summary.GetProperty("pending")[0].GetProperty("isDraft").GetBoolean());
        Assert.Equal(now.UtcDateTime, summary.GetProperty("generatedAtUtc").GetDateTime());
        Assert.Equal(1, summary.GetProperty("resultCount").GetInt32());
        Assert.Equal(0, (await AcademicCourseTests.Read(await client.GetAsync("/api/v1/coursework/activity?academicYear=2027%2F2028"))).GetProperty("pendingCount").GetInt32());
        var result = summary.GetProperty("results")[0];
        Assert.Equal(0m, result.GetProperty("assessmentNumber").GetDecimal());
        Assert.Equal("Valores", result.GetProperty("scale").GetProperty("name").GetString());
        Assert.Equal(20m, result.GetProperty("scale").GetProperty("maximum").GetDecimal());
        Assert.DoesNotContain("privad", summary.GetRawText(), StringComparison.OrdinalIgnoreCase);
        // A second teacher has the same academic context, but their tasks and reviews stay separate.
        await AcademicCourseTests.Login(client, "admin-a@example.test");
        var otherTeacher = (await AcademicCourseTests.Read(await client.PostAsJsonAsync("/api/v1/identity/users", new { Email = "activity-teacher@example.test", Password = IdentityFactory.Password, Name = "Outro professor", Role = "Teacher" }), HttpStatusCode.Created)).GetProperty("id").GetInt32();
        await AcademicCourseTests.Read(await client.PostAsJsonAsync(AcademicAssignmentTests.Route(ids.Course, ids.Class), new { ClientId = Guid.NewGuid(), TeacherId = otherTeacher, UnitId = unit }), HttpStatusCode.Created);
        var peer = (await AcademicCourseTests.Read(await client.PostAsJsonAsync("/api/v1/identity/users", new { Email = "activity-peer@example.test", Password = IdentityFactory.Password, Name = "Outro aluno", Role = "Student" }), HttpStatusCode.Created)).GetProperty("id").GetInt32();
        await AcademicCourseTests.Read(await client.PostAsJsonAsync(AcademicEnrolmentTests.Route(ids.Course, ids.Class), new { ClientId = Guid.NewGuid(), StudentId = peer }), HttpStatusCode.Created);
        await AcademicCourseTests.Login(client, "activity-teacher@example.test");
        var otherTask = await Create("Outro professor", now.UtcDateTime.AddDays(1));
        client.DefaultRequestHeaders.Authorization = studentAuth;
        await AcademicCourseTests.Read(await client.PutAsJsonAsync($"/api/v1/coursework/{otherTask}/submission", new { RowVersion = (long?)null, Text = "Resposta privada" }));
        await AcademicCourseTests.Read(await client.PostAsJsonAsync($"/api/v1/coursework/{otherTask}/submission/submit", new { RowVersion = 1, ClientId = Guid.NewGuid() }));
        await AcademicCourseTests.Login(client, "activity-peer@example.test");
        await AcademicCourseTests.Read(await client.PutAsJsonAsync($"/api/v1/coursework/{review}/submission", new { RowVersion = (long?)null, Text = "Resposta do colega" }));
        await AcademicCourseTests.Read(await client.PostAsJsonAsync($"/api/v1/coursework/{review}/submission/submit", new { RowVersion = 1, ClientId = Guid.NewGuid() }));
        client.DefaultRequestHeaders.Authorization = teacherAuth;
        var twoReviews = (await AcademicCourseTests.Read(await client.GetAsync("/api/v1/coursework?academicYear=2026%2F2027&pageSize=1"))).GetProperty("search").GetProperty("summary");
        Assert.Equal(2, twoReviews.GetProperty("pendingReviewCount").GetInt32());
        Assert.Equal(1, twoReviews.GetProperty("pendingReviewTaskCount").GetInt32());
        await AcademicCourseTests.Read(await client.PutAsJsonAsync($"/api/v1/coursework/{review}/submissions/{peer}/assessment", new { RowVersion = 2, Number = 15m }));
        await AcademicCourseTests.Login(client, "activity-peer@example.test");
        await AcademicCourseTests.Read(await client.PutAsJsonAsync($"/api/v1/coursework/{graded}/submission", new { RowVersion = (long?)null, Text = "Resposta do colega" }));
        await AcademicCourseTests.Read(await client.PostAsJsonAsync($"/api/v1/coursework/{graded}/submission/submit", new { RowVersion = 1, ClientId = Guid.NewGuid() }));
        client.DefaultRequestHeaders.Authorization = teacherAuth;
        await AcademicCourseTests.Read(await client.PutAsJsonAsync($"/api/v1/coursework/{graded}/submissions/{peer}/assessment", new { RowVersion = 2, Number = 20m, Feedback = "Comentário do colega" }));
        var listSummary = (await AcademicCourseTests.Read(await client.GetAsync("/api/v1/coursework?academicYear=2026%2F2027&search=NoMatch&pageSize=1"))).GetProperty("search").GetProperty("summary");
        Assert.Equal(1, listSummary.GetProperty("pendingReviewCount").GetInt32());
        Assert.Equal(1, listSummary.GetProperty("pendingReviewTaskCount").GetInt32());
        var isolatedTeacher = await AcademicCourseTests.Read(await client.GetAsync(Activity));
        Assert.Equal(6, isolatedTeacher.GetProperty("pendingCount").GetInt32());
        Assert.Equal(1, isolatedTeacher.GetProperty("reviewCount").GetInt32());
        client.DefaultRequestHeaders.Authorization = studentAuth;
        var ownOnly = await AcademicCourseTests.Read(await client.GetAsync(Activity));
        Assert.Equal(1, ownOnly.GetProperty("resultCount").GetInt32());
        Assert.DoesNotContain("colega", ownOnly.GetRawText(), StringComparison.OrdinalIgnoreCase);
        client.DefaultRequestHeaders.Authorization = teacherAuth;
        await AcademicCourseTests.Read(await client.PostAsJsonAsync($"/api/v1/coursework/{graded}/submissions/{ids.Student}/assessment/remove", new { RowVersion = 3 }));
        Assert.Equal(2, (await AcademicCourseTests.Read(await client.GetAsync(Activity))).GetProperty("reviewCount").GetInt32());
        client.DefaultRequestHeaders.Authorization = studentAuth;
        Assert.Equal(0, (await AcademicCourseTests.Read(await client.GetAsync(Activity))).GetProperty("resultCount").GetInt32());
        client.DefaultRequestHeaders.Authorization = teacherAuth;
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<SchoolGetherDbContext>();
            await db.Database.ExecuteSqlInterpolatedAsync($"UPDATE user_account SET lockout_end={now.AddHours(1)} WHERE id={ids.Student}");
            Assert.Equal(0, (await AcademicCourseTests.Read(await client.GetAsync(Activity))).GetProperty("reviewCount").GetInt32());
            var blockedSummary = (await AcademicCourseTests.Read(await client.GetAsync("/api/v1/coursework?academicYear=2026%2F2027&pageSize=1"))).GetProperty("search").GetProperty("summary");
            Assert.Equal(0, blockedSummary.GetProperty("pendingReviewCount").GetInt32());
            Assert.Equal(0, blockedSummary.GetProperty("pendingReviewTaskCount").GetInt32());
            await db.Database.ExecuteSqlInterpolatedAsync($"UPDATE user_account SET lockout_end=NULL, is_active={false} WHERE id={ids.Student}");
            Assert.Equal(0, (await AcademicCourseTests.Read(await client.GetAsync(Activity))).GetProperty("reviewCount").GetInt32());
            await db.Database.ExecuteSqlInterpolatedAsync($"UPDATE user_account SET is_active={true} WHERE id={ids.Student}");
        }
        await AcademicCourseTests.Login(client, "admin-a@example.test");
        await AcademicCourseTests.Read(await client.PostAsJsonAsync(AcademicEnrolmentTests.Route(ids.Course, ids.Class) + $"/{enrolment.GetProperty("id").GetInt32()}/cancel", new { RowVersion = 1 }));
        client.DefaultRequestHeaders.Authorization = teacherAuth;
        Assert.Equal(0, (await AcademicCourseTests.Read(await client.GetAsync(Activity))).GetProperty("reviewCount").GetInt32());
        var revokedSummary = (await AcademicCourseTests.Read(await client.GetAsync("/api/v1/coursework?academicYear=2026%2F2027&pageSize=1"))).GetProperty("search").GetProperty("summary");
        Assert.Equal(0, revokedSummary.GetProperty("pendingReviewCount").GetInt32());
        Assert.Equal(0, revokedSummary.GetProperty("pendingReviewTaskCount").GetInt32());
        client.DefaultRequestHeaders.Authorization = studentAuth;
        Assert.Equal(0, (await AcademicCourseTests.Read(await client.GetAsync(Activity))).GetProperty("pendingCount").GetInt32());
        await AcademicCourseTests.Login(client, "student-b@example.test");
        Assert.Equal(0, (await AcademicCourseTests.Read(await client.GetAsync(Activity))).GetProperty("pendingCount").GetInt32());
    }

    [Fact]
    public async Task Reviews_and_results_limit_tasks_after_full_counts_and_preserve_mentions_comments_and_numeric_scale()
    {
        await using var factory = new IdentityFactory(); await factory.SeedAsync(); using var client = factory.CreateClient();
        var ids = await AcademicEnrolmentTests.Setup(factory, client);
        int teacher, unit;
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<SchoolGetherDbContext>();
            teacher = await db.Users.Where(x => x.Email == "teacher-a@example.test").Select(x => x.Id).SingleAsync();
            unit = await db.ClassUnits.IgnoreQueryFilters().Where(x => x.ClassId == ids.Class).Select(x => x.UnitId).SingleAsync();
        }
        await AcademicCourseTests.Read(await client.PostAsJsonAsync(AcademicEnrolmentTests.Route(ids.Course, ids.Class), new { ClientId = Guid.NewGuid(), StudentId = ids.Student }), HttpStatusCode.Created);
        await AcademicCourseTests.Read(await client.PostAsJsonAsync(AcademicAssignmentTests.Route(ids.Course, ids.Class), new { ClientId = Guid.NewGuid(), TeacherId = teacher, UnitId = unit }), HttpStatusCode.Created);
        await AcademicCourseTests.Login(client, "teacher-a@example.test"); var teacherAuth = client.DefaultRequestHeaders.Authorization;
        var tasks = new List<int>();
        for (var i = 0; i < 8; i++)
        {
            var created = await AcademicCourseTests.Read(await client.PostAsJsonAsync("/api/v1/coursework", new { ClientId = Guid.NewGuid(), CourseId = ids.Course, ClassId = ids.Class, UnitId = unit, AcademicYear = "2026/2027", Title = $"Entrega {i}", Instructions = "Enunciado", DueAtUtc = DateTime.UtcNow.AddDays(-1) }), HttpStatusCode.Created);
            var id = created.GetProperty("id").GetInt32(); tasks.Add(id);
            if (i == 0) await AcademicCourseTests.Read(await client.PutAsJsonAsync($"/api/v1/coursework/{id}/assessment-scale", new { RowVersion = 1, Scale = new { Kind = "Qualitative", Name = "Menções", Labels = new[] { "Bom", "Muito bom" } } }));
            if (i == 1) await AcademicCourseTests.Read(await client.PutAsJsonAsync($"/api/v1/coursework/{id}/assessment-scale", new { RowVersion = 1, Scale = new { Kind = "Numeric", Name = "Personalizada", Minimum = -5m, Maximum = 5m, DecimalPlaces = 2 } }));
            await AcademicCourseTests.Read(await client.PostAsJsonAsync($"/api/v1/coursework/{id}/publish", new { RowVersion = i < 2 ? 2 : 1 }));
        }
        await AcademicCourseTests.Login(client, "student-a@example.test"); var studentAuth = client.DefaultRequestHeaders.Authorization;
        foreach (var id in tasks)
        {
            await AcademicCourseTests.Read(await client.PutAsJsonAsync($"/api/v1/coursework/{id}/submission", new { RowVersion = (long?)null, Text = "Resposta privada" }));
            await AcademicCourseTests.Read(await client.PostAsJsonAsync($"/api/v1/coursework/{id}/submission/submit", new { RowVersion = 1, ClientId = Guid.NewGuid() }));
        }
        client.DefaultRequestHeaders.Authorization = teacherAuth;
        var initial = await AcademicCourseTests.Read(await client.GetAsync(Activity));
        Assert.Equal(8, initial.GetProperty("reviewCount").GetInt32()); Assert.Equal(6, initial.GetProperty("reviews").GetArrayLength());
        var fullSummary = (await AcademicCourseTests.Read(await client.GetAsync("/api/v1/coursework?academicYear=2026%2F2027&pageSize=1&search=NoMatch"))).GetProperty("search").GetProperty("summary");
        Assert.Equal(8, fullSummary.GetProperty("pendingReviewCount").GetInt32());
        Assert.Equal(8, fullSummary.GetProperty("pendingReviewTaskCount").GetInt32());
        // A comment on a scaled task makes a result available but still needs a grade.
        await AcademicCourseTests.Read(await client.PutAsJsonAsync($"/api/v1/coursework/{tasks[1]}/submissions/{ids.Student}/assessment", new { RowVersion = 2, Feedback = "Revê este ponto" }));
        Assert.Equal(8, (await AcademicCourseTests.Read(await client.GetAsync(Activity))).GetProperty("reviewCount").GetInt32());
        await AcademicCourseTests.Read(await client.PutAsJsonAsync($"/api/v1/coursework/{tasks[0]}/submissions/{ids.Student}/assessment", new { RowVersion = 2, Label = "Muito bom" }));
        await AcademicCourseTests.Read(await client.PutAsJsonAsync($"/api/v1/coursework/{tasks[1]}/submissions/{ids.Student}/assessment", new { RowVersion = 3, Number = -2.25m, Feedback = "Comentário" }));
        foreach (var id in tasks.Skip(2)) await AcademicCourseTests.Read(await client.PutAsJsonAsync($"/api/v1/coursework/{id}/submissions/{ids.Student}/assessment", new { RowVersion = 2, Feedback = "Comentário disponível" }));
        Assert.Equal(0, (await AcademicCourseTests.Read(await client.GetAsync(Activity))).GetProperty("reviewCount").GetInt32());
        client.DefaultRequestHeaders.Authorization = studentAuth;
        var summary = await AcademicCourseTests.Read(await client.GetAsync(Activity));
        Assert.Equal(8, summary.GetProperty("resultCount").GetInt32()); Assert.Equal(6, summary.GetProperty("results").GetArrayLength());
        Assert.Equal(tasks.Skip(2).Reverse(), summary.GetProperty("results").EnumerateArray().Select(x => x.GetProperty("taskId").GetInt32()));
        // Update the two older results so both scale kinds are present in the six newest rows.
        client.DefaultRequestHeaders.Authorization = teacherAuth;
        await AcademicCourseTests.Read(await client.PutAsJsonAsync($"/api/v1/coursework/{tasks[0]}/submissions/{ids.Student}/assessment", new { RowVersion = 3, Label = "Bom" }));
        await AcademicCourseTests.Read(await client.PutAsJsonAsync($"/api/v1/coursework/{tasks[1]}/submissions/{ids.Student}/assessment", new { RowVersion = 4, Number = -1.25m }));
        client.DefaultRequestHeaders.Authorization = studentAuth;
        var results = (await AcademicCourseTests.Read(await client.GetAsync(Activity))).GetProperty("results");
        Assert.Equal(-1.25m, results[0].GetProperty("assessmentNumber").GetDecimal());
        Assert.Equal(-5m, results[0].GetProperty("scale").GetProperty("minimum").GetDecimal());
        Assert.Equal(2, results[0].GetProperty("scale").GetProperty("decimalPlaces").GetInt32());
        Assert.Equal("Bom", results[1].GetProperty("assessmentLabel").GetString());
        Assert.Equal(2, results[1].GetProperty("scale").GetProperty("labels").GetArrayLength());
    }

    [Fact]
    public async Task Summary_rejects_anonymous_admin_and_invalid_year()
    {
        await using var factory = new IdentityFactory(); await factory.SeedAsync(); using var client = factory.CreateClient();
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync(Activity)).StatusCode);
        await AcademicCourseTests.Login(client, "admin-a@example.test");
        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync(Activity)).StatusCode);
        await AcademicCourseTests.Login(client, "teacher-a@example.test");
        Assert.Equal(HttpStatusCode.BadRequest, (await client.GetAsync("/api/v1/coursework/activity?academicYear=bad")).StatusCode);
    }

    sealed class FixedClock(DateTimeOffset now) : TimeProvider { public override DateTimeOffset GetUtcNow() => now; }
    sealed class ActivityQueryProbe : DbCommandInterceptor
    {
        public bool Enabled;
        public List<string> Commands { get; } = [];
        public override ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(DbCommand command, CommandEventData data,
            InterceptionResult<DbDataReader> result, CancellationToken ct = default)
        { if (Enabled) Commands.Add(command.CommandText); return new(result); }
    }
}

public sealed class MySqlCourseworkActivityTests
{
    [MySqlFact]
    public Task Projection_counts_and_limits_with_mysql() => CourseworkActivityTests.VerifyAsync(Environment.GetEnvironmentVariable("SCHOOLGETHER_TEST_MYSQL"));
}
