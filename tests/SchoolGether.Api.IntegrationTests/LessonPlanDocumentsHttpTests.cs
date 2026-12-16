using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using SchoolGether.Infrastructure.Persistence;

namespace SchoolGether.Api.IntegrationTests;

public sealed class LessonPlanDocumentsHttpTests
{
    [Fact]
    public async Task Documents_are_atomic_retryable_and_obey_plan_authorization()
    {
        var root = Path.Combine(Path.GetTempPath(), "schoolgether-plan-test-" + Guid.NewGuid().ToString("N"));
        var failure = new FailPlanSave();
        await using var factory = new IdentityFactory(interceptors: [failure]); await factory.SeedAsync();
        using var configured = factory.WithWebHostBuilder(b => b.ConfigureAppConfiguration((_, c) => c.AddInMemoryCollection(new Dictionary<string, string?> { ["LearningFiles:Enabled"] = "true", ["LearningFiles:Root"] = root })));
        using var client = configured.CreateClient();
        try
        {
            var ids = await AcademicEnrolmentTests.Setup(factory, client);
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
            var teacherToken = client.DefaultRequestHeaders.Authorization;
            var body = new { ClientId = Guid.NewGuid(), CourseId = ids.Course, ClassId = ids.Class, UnitId = unit, AcademicYear = "2026/2027", Title = "Documentos", Date = "2026-12-16", Content = "Conteúdo" };
            using (var invalid = Upload(body, true)) Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsync(Route, invalid)).StatusCode);
            Assert.Empty(Directory.GetFiles(root));
            failure.Enabled = true;
            using (var failed = Upload(body)) Assert.Equal(HttpStatusCode.InternalServerError, (await client.PostAsync(Route, failed)).StatusCode);
            Assert.Empty(Directory.GetFiles(root)); failure.Enabled = false;
            using var upload = Upload(body);
            var created = await AcademicCourseTests.Read(await client.PostAsync(Route, upload), HttpStatusCode.Created);
            var id = created.GetProperty("id").GetInt32();
            var documents = created.GetProperty("documents").EnumerateArray().ToArray();
            Assert.Equal(2, documents.Length);
            Assert.Equal("ficha.pdf", documents[0].GetProperty("name").GetString());
            Assert.False(documents[0].TryGetProperty("key", out _));
            var document = documents[0].GetProperty("id").GetGuid();
            using (var retry = Upload(body)) Assert.Equal(id, (await AcademicCourseTests.Read(await client.PostAsync(Route, retry), HttpStatusCode.Created)).GetProperty("id").GetInt32());
            Assert.Equal(2, Directory.GetFiles(root).Length);
            using (var scope = configured.Services.CreateScope())
            {
                Assert.Equal(2 * LearningMaterialFilesHttpTests.Pdf.Length, await scope.ServiceProvider.GetRequiredService<SchoolGether.Application.Learning.ILearningFileUsageDirectory>().UsageAsync(factory.InstitutionA, default));
                foreach (var file in Directory.GetFiles(root)) File.SetLastWriteTimeUtc(file, DateTime.UtcNow.AddDays(-2));
                Assert.Equal(0, await scope.ServiceProvider.GetRequiredService<SchoolGether.Infrastructure.Learning.LearningFileCleanup>().RunOnceAsync(default));
            }
            using (var changed = Upload(body with { Title = "Diferente" })) Assert.Equal(HttpStatusCode.Conflict, (await client.PostAsync(Route, changed)).StatusCode);
            Assert.Equal(2, Directory.GetFiles(root).Length);
            var path = $"/api/v1/learning/lesson-plans/{id}/documents/{document}";
            using (var download = await client.GetAsync(path))
            {
                Assert.Equal(LearningMaterialFilesHttpTests.Pdf, await download.Content.ReadAsByteArrayAsync());
                Assert.Equal("attachment", download.Content.Headers.ContentDisposition?.DispositionType);
                Assert.Contains("no-store", download.Headers.CacheControl!.ToString());
            }
            await AcademicCourseTests.Login(client, "student-a@example.test");
            Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync(path)).StatusCode);
            client.DefaultRequestHeaders.Authorization = teacherToken;
            await AcademicCourseTests.Read(await client.PutAsJsonAsync($"/api/v1/learning/lesson-plans/{id}", new { RowVersion = 1, body.Title, body.Date, body.Content, IsPublished = true }));
            await AcademicCourseTests.Login(client, "student-a@example.test");
            Assert.Equal(HttpStatusCode.OK, (await client.GetAsync(path)).StatusCode);
            using (var forbidden = Upload(body)) Assert.Equal(HttpStatusCode.Forbidden, (await client.PostAsync(Route, forbidden)).StatusCode);
            await AcademicCourseTests.Login(client, "admin-b@example.test");
            await AcademicCourseTests.Read(await client.PostAsJsonAsync("/api/v1/identity/users", new { Email = "plans-other@example.test", Password = IdentityFactory.Password, Name = "Outro professor", Role = "Teacher" }), HttpStatusCode.Created);
            await AcademicCourseTests.Login(client, "plans-other@example.test");
            Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync(path)).StatusCode);
        }
        finally { if (Directory.Exists(root)) Directory.Delete(root, true); }
    }
    sealed class FailPlanSave : SaveChangesInterceptor
    {
        public bool Enabled;
        public override ValueTask<InterceptionResult<int>> SavingChangesAsync(DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
        {
            if (Enabled && eventData.Context!.ChangeTracker.Entries<SchoolGether.Domain.Learning.LessonPlan>().Any(x => x.State == EntityState.Added)) throw new InvalidOperationException("Simulated plan save failure");
            return ValueTask.FromResult(result);
        }
    }
    const string Route = "/api/v1/learning/lesson-plans/documents";
    static MultipartFormDataContent Upload(object request, bool invalid = false)
    {
        var form = new MultipartFormDataContent(); form.Add(new StringContent(JsonSerializer.Serialize(request)), "request");
        form.Add(new ByteArrayContent(LearningMaterialFilesHttpTests.Pdf), "files", "ficha.pdf");
        form.Add(new ByteArrayContent(invalid ? "invalid"u8.ToArray() : LearningMaterialFilesHttpTests.Pdf), "files", "segunda.pdf");
        return form;
    }
}
