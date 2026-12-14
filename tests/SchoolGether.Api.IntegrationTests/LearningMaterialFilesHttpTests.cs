using System.Net;
using System.Net.Http.Json;
using System.Text;
using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using SchoolGether.Infrastructure.Persistence;
using SchoolGether.Infrastructure.Learning;
using SchoolGether.Domain.Learning;

namespace SchoolGether.Api.IntegrationTests;

public sealed class LearningMaterialFilesHttpTests
{
    [Fact]
    public Task Private_file_requires_authorized_context_and_published_material() => VerifyAsync(null);

    internal static async Task VerifyAsync(string? connection)
    {
        var root = Path.Combine(Path.GetTempPath(), "schoolgether-material-test-" + Guid.NewGuid().ToString("N"));
        var failure = new FailAttachmentSave();
        await using var factory = new IdentityFactory(mySqlConnectionString: connection, migrationTarget: connection is null ? null : "20261206143509_ChatAndCoursework", interceptors: [failure]);
        await factory.SeedAsync();
        using var configured = factory.WithWebHostBuilder(b => b.ConfigureLogging(l => l.ClearProviders()).ConfigureAppConfiguration((_, c) => c.AddInMemoryCollection(new Dictionary<string, string?>
        { ["LearningFiles:Enabled"] = "true", ["LearningFiles:Root"] = root })));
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
                if (connection is not null)
                {
                    var legacyKey = Guid.NewGuid(); var now = DateTime.UtcNow; var hash = new string('A', 64);
                    await db.Database.ExecuteSqlInterpolatedAsync($"INSERT INTO learning_material (institution_id,teacher_id,client_id,course_id,class_id,unit_id,academic_year,title,content,is_published,create_hash,is_archived,row_version,created_at) VALUES ({factory.InstitutionA},{teacher},{legacyKey},{ids.Course},{ids.Class},{unit},{"2026/2027"},{"Material anterior à atualização"},{"Conteúdo a preservar"},{false},{hash},{true},{1},{now})");
                    await db.Database.MigrateAsync();
                    var preserved = await db.LearningMaterials.IgnoreQueryFilters().SingleAsync(x => x.ClientId == legacyKey);
                    Assert.Equal("Conteúdo a preservar", preserved.Content); Assert.Equal(1, preserved.RowVersion); Assert.True(preserved.IsArchived); Assert.Null(preserved.FileKey);
                }
            }
            var enrolment = await AcademicCourseTests.Read(await client.PostAsJsonAsync(AcademicEnrolmentTests.Route(ids.Course, ids.Class), new { ClientId = Guid.NewGuid(), StudentId = ids.Student }), HttpStatusCode.Created);
            await AcademicCourseTests.Read(await client.PostAsJsonAsync(AcademicAssignmentTests.Route(ids.Course, ids.Class), new { ClientId = Guid.NewGuid(), TeacherId = teacher, UnitId = unit }), HttpStatusCode.Created);
            var other = await AcademicCourseTests.Read(await client.PostAsJsonAsync("/api/v1/identity/users", new { Email = "files-other@example.test", Password = IdentityFactory.Password, Name = "Outro professor", Role = "Teacher" }), HttpStatusCode.Created);
            await AcademicCourseTests.Read(await client.PostAsJsonAsync(AcademicAssignmentTests.Route(ids.Course, ids.Class), new { ClientId = Guid.NewGuid(), TeacherId = other.GetProperty("id").GetInt32(), UnitId = unit }), HttpStatusCode.Created);
            await AcademicCourseTests.Login(client, "files-other@example.test");
            var otherToken = client.DefaultRequestHeaders.Authorization;
            await AcademicCourseTests.Login(client, "teacher-a@example.test");
            var teacherToken = client.DefaultRequestHeaders.Authorization;
            var created = await AcademicCourseTests.Read(await client.PostAsJsonAsync("/api/v1/learning/materials", new { ClientId = Guid.NewGuid(), CourseId = ids.Course, ClassId = ids.Class, UnitId = unit, AcademicYear = "2026/2027", Title = "Ficha com anexo", Content = "Resolver os exercícios", IsPublished = false }), HttpStatusCode.Created);
            var id = created.GetProperty("id").GetInt32();
            var key = Guid.NewGuid();
            failure.Enabled = true;
            using (var failed = Upload(key, 1)) Assert.Equal(HttpStatusCode.InternalServerError, (await client.PostAsync($"/api/v1/learning/materials/{id}/file", failed)).StatusCode);
            Assert.Empty(Directory.GetFiles(root));
            failure.Enabled = false;
            using var upload = Upload(key, 1);
            var attached = await AcademicCourseTests.Read(await client.PostAsync($"/api/v1/learning/materials/{id}/file", upload));
            Assert.Equal("ficha.pdf", attached.GetProperty("file").GetProperty("name").GetString());
            using var repeat = Upload(key, 1);
            Assert.Equal(HttpStatusCode.OK, (await client.PostAsync($"/api/v1/learning/materials/{id}/file", repeat)).StatusCode);
            client.DefaultRequestHeaders.Authorization = otherToken;
            Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync($"/api/v1/learning/materials/{id}/file")).StatusCode);
            using (var stolen = Upload(Guid.NewGuid(), 2)) Assert.Equal(HttpStatusCode.NotFound, (await client.PostAsync($"/api/v1/learning/materials/{id}/file", stolen)).StatusCode);
            await AcademicCourseTests.Login(client, "student-a@example.test");
            var studentToken = client.DefaultRequestHeaders.Authorization;
            Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync($"/api/v1/learning/materials/{id}/file")).StatusCode);
            client.DefaultRequestHeaders.Authorization = teacherToken;
            await AcademicCourseTests.Read(await client.PutAsJsonAsync($"/api/v1/learning/materials/{id}", new { RowVersion = 2, Title = "Ficha com anexo", Content = "Resolver os exercícios", IsPublished = true }));
            client.DefaultRequestHeaders.Authorization = studentToken;
            using var download = await client.GetAsync($"/api/v1/learning/materials/{id}/file");
            Assert.Equal(HttpStatusCode.OK, download.StatusCode);
            Assert.Equal(Pdf, await download.Content.ReadAsByteArrayAsync());
            Assert.Equal("attachment", download.Content.Headers.ContentDisposition?.DispositionType);
            using var forbiddenUpload = Upload(Guid.NewGuid(), 3);
            Assert.Equal(HttpStatusCode.Forbidden, (await client.PostAsync($"/api/v1/learning/materials/{id}/file", forbiddenUpload)).StatusCode);
            await AcademicCourseTests.Login(client, "admin-a@example.test");
            Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync($"/api/v1/learning/materials/{id}/file")).StatusCode);
            await AcademicCourseTests.Read(await client.PostAsJsonAsync($"{AcademicEnrolmentTests.Route(ids.Course, ids.Class)}/{enrolment.GetProperty("id").GetInt32()}/cancel", new { RowVersion = 1 }));
            client.DefaultRequestHeaders.Authorization = studentToken;
            Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync($"/api/v1/learning/materials/{id}/file")).StatusCode);
            await AcademicCourseTests.Login(client, "student-b@example.test");
            Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync($"/api/v1/learning/materials/{id}/file")).StatusCode);
            using (var maintenance = configured.Services.CreateScope())
            {
                var storage = maintenance.ServiceProvider.GetRequiredService<LearningFileStorage>();
                var cleanup = maintenance.ServiceProvider.GetRequiredService<LearningFileCleanup>();
                var original = Directory.GetFiles(root).Single(); File.SetLastWriteTimeUtc(original, DateTime.UtcNow.AddDays(-3));
                using var bytes = new MemoryStream(Pdf);
                var orphan = await storage.SaveAsync("orphan.pdf", bytes, default);
                File.SetLastWriteTimeUtc(Path.Combine(root, orphan.Key), DateTime.UtcNow.AddDays(-3));
                Assert.Equal(0, await cleanup.RunOnceAsync(default)); // Upload still active.
                storage.Release(orphan.Key);
                Assert.Equal(1, await cleanup.RunOnceAsync(default));
                Assert.True(File.Exists(original)); // Even old referenced files remain intact.
            }
            if (connection is not null)
            {
                client.DefaultRequestHeaders.Authorization = teacherToken;
                async Task<int> CreateMaterial(HttpClient actor)
                {
                    var createdMaterial = await AcademicCourseTests.Read(await actor.PostAsJsonAsync("/api/v1/learning/materials", new { ClientId = Guid.NewGuid(), CourseId = ids.Course, ClassId = ids.Class, UnitId = unit, AcademicYear = "2026/2027", Title = "Reserva de armazenamento", Content = "Teste de quota", IsPublished = false }), HttpStatusCode.Created);
                    return createdMaterial.GetProperty("id").GetInt32();
                }
                var tenMb = new byte[10 * 1024 * 1024]; Pdf.CopyTo(tenMb, 0);
                for (var n = 0; n < 9; n++)
                {
                    var baseline = await CreateMaterial(client);
                    var bytes = n == 0 ? tenMb[..(tenMb.Length - Pdf.Length)] : tenMb;
                    using var part = Upload(Guid.NewGuid(), 1, bytes);
                    Assert.Equal(HttpStatusCode.OK, (await client.PostAsync($"/api/v1/learning/materials/{baseline}/file", part)).StatusCode);
                }
                using var secondTeacher = configured.CreateClient(); secondTeacher.DefaultRequestHeaders.Authorization = otherToken;
                var firstCandidate = await CreateMaterial(client); var secondCandidate = await CreateMaterial(secondTeacher);
                using var firstPart = Upload(Guid.NewGuid(), 1, tenMb); using var secondPart = Upload(Guid.NewGuid(), 1, tenMb);
                var attempts = await Task.WhenAll(client.PostAsync($"/api/v1/learning/materials/{firstCandidate}/file", firstPart), secondTeacher.PostAsync($"/api/v1/learning/materials/{secondCandidate}/file", secondPart));
                Assert.Single(attempts, x => x.StatusCode == HttpStatusCode.OK);
                Assert.Single(attempts, x => x.StatusCode == HttpStatusCode.Conflict);
                using var scope = factory.Services.CreateScope(); var db = scope.ServiceProvider.GetRequiredService<SchoolGetherDbContext>();
                Assert.Equal(100L * 1024 * 1024, await db.LearningMaterials.IgnoreQueryFilters().SumAsync(x => x.FileSize ?? 0));
                Assert.Equal(11, Directory.GetFiles(root).Length);
                var winner = attempts[0].IsSuccessStatusCode ? client : secondTeacher;
                var winnerId = attempts[0].IsSuccessStatusCode ? firstCandidate : secondCandidate;
                await AcademicCourseTests.Read(await winner.PostAsJsonAsync($"/api/v1/learning/materials/{winnerId}/archive", new { RowVersion = 2 }));
                var finalCandidate = await CreateMaterial(client);
                using var overQuota = Upload(Guid.NewGuid(), 1);
                Assert.Equal(HttpStatusCode.Conflict, (await client.PostAsync($"/api/v1/learning/materials/{finalCandidate}/file", overQuota)).StatusCode);
            }
        }
        finally
        {
            var absolute = Path.GetFullPath(root);
            if (Path.GetDirectoryName(absolute) != Path.TrimEndingDirectorySeparator(Path.GetFullPath(Path.GetTempPath())) || !Path.GetFileName(absolute).StartsWith("schoolgether-material-test-", StringComparison.Ordinal)) throw new InvalidOperationException("UnsafeTestCleanup");
            if (Directory.Exists(absolute)) Directory.Delete(absolute, true);
        }
    }

    internal static readonly byte[] Pdf = Encoding.ASCII.GetBytes("%PDF-1.7\n1 0 obj << /Type /Catalog >> endobj\n%%EOF\n");
    static MultipartFormDataContent Upload(Guid id, long version, byte[]? bytes = null)
    {
        var content = new MultipartFormDataContent();
        content.Add(new StringContent(id.ToString()), "clientId");
        content.Add(new StringContent(version.ToString(System.Globalization.CultureInfo.InvariantCulture)), "rowVersion");
        content.Add(new ByteArrayContent(bytes ?? Pdf), "file", "ficha.pdf");
        return content;
    }

    sealed class FailAttachmentSave : SaveChangesInterceptor
    {
        public bool Enabled;
        public override ValueTask<InterceptionResult<int>> SavingChangesAsync(DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
        {
            if (Enabled && eventData.Context!.ChangeTracker.Entries<LearningMaterial>().Any(x => x.State == EntityState.Modified && x.Property(p => p.FileKey).IsModified)) throw new InvalidOperationException("Simulated attachment persistence failure");
            return ValueTask.FromResult(result);
        }
    }
}
