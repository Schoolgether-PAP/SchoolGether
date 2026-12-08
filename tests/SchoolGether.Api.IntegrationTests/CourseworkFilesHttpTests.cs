using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using SchoolGether.Infrastructure.Persistence;
using SchoolGether.Application.Learning;
using SchoolGether.Application.Coursework;
using SchoolGether.Infrastructure.Learning;

namespace SchoolGether.Api.IntegrationTests;

public sealed class CourseworkFilesHttpTests
{
    [Fact] public Task Files_are_private_replaceable_before_submit_and_fixed_after_submit() => VerifyAsync(null);
    internal static async Task VerifyAsync(string? connection)
    {
        var root = Path.Combine(Path.GetTempPath(), "schoolgether-coursework-files-" + Guid.NewGuid().ToString("N"));
        await using var factory = new IdentityFactory(mySqlConnectionString: connection, migrationTarget: connection is null ? null : "20261208170147_LearningMaterialFiles"); await factory.SeedAsync();
        using var configured = factory.WithWebHostBuilder(b => b.ConfigureLogging(l => l.ClearProviders()).ConfigureAppConfiguration((_, c) => c.AddInMemoryCollection(new Dictionary<string, string?> { ["LearningFiles:Enabled"] = "true", ["LearningFiles:Root"] = root })));
        using var client = configured.CreateClient();
        try
        {
            var ids = await AcademicEnrolmentTests.Setup(factory, client); int teacher, unit;
            using (var scope = factory.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<SchoolGetherDbContext>();
                teacher = await db.Users.Where(x => x.Email == "teacher-a@example.test").Select(x => x.Id).SingleAsync();
                unit = await db.ClassUnits.IgnoreQueryFilters().Where(x => x.ClassId == ids.Class).Select(x => x.UnitId).SingleAsync();
                if (connection is not null)
                {
                    var legacyKey = Guid.NewGuid(); var now = DateTime.UtcNow; var due = now.AddDays(1); var hash = new string('A', 64);
                    await db.Database.ExecuteSqlInterpolatedAsync($"INSERT INTO coursework_task (institution_id,teacher_id,client_id,course_id,class_id,unit_id,academic_year,title,instructions,due_at_utc,create_hash,is_published,is_archived,row_version,created_at) VALUES ({factory.InstitutionA},{teacher},{legacyKey},{ids.Course},{ids.Class},{unit},{"2026/2027"},{"Tarefa anterior"},{"Enunciado a preservar"},{due},{hash},{true},{true},{3},{now})");
                    var legacyId = (await db.Database.SqlQuery<int>($"SELECT id AS Value FROM coursework_task WHERE client_id={legacyKey}").ToArrayAsync()).Single();
                    var submitKey = Guid.NewGuid();
                    await db.Database.ExecuteSqlInterpolatedAsync($"INSERT INTO coursework_submission (institution_id,task_id,student_id,text,submitted_at,submit_client_id,is_late,feedback,row_version,created_at) VALUES ({factory.InstitutionA},{legacyId},{ids.Student},{"Resposta anterior"},{now},{submitKey},{false},{"Comentário anterior"},{3},{now})");
                    await db.Database.MigrateAsync();
                    var preserved = await db.CourseworkSubmissions.IgnoreQueryFilters().SingleAsync(x => x.TaskId == legacyId);
                    Assert.Equal("Resposta anterior", preserved.Text); Assert.Equal("Comentário anterior", preserved.Feedback); Assert.NotNull(preserved.SubmittedAt); Assert.Equal(3, preserved.RowVersion); Assert.Null(preserved.FileKey);
                }
            }
            await AcademicCourseTests.Read(await client.PostAsJsonAsync(AcademicEnrolmentTests.Route(ids.Course, ids.Class), new { ClientId = Guid.NewGuid(), StudentId = ids.Student }), HttpStatusCode.Created);
            await AcademicCourseTests.Read(await client.PostAsJsonAsync(AcademicAssignmentTests.Route(ids.Course, ids.Class), new { ClientId = Guid.NewGuid(), TeacherId = teacher, UnitId = unit }), HttpStatusCode.Created);
            await AcademicCourseTests.Login(client, "teacher-a@example.test"); var teacherToken = client.DefaultRequestHeaders.Authorization;
            var task = await AcademicCourseTests.Read(await client.PostAsJsonAsync("/api/v1/coursework", new { ClientId = Guid.NewGuid(), CourseId = ids.Course, ClassId = ids.Class, UnitId = unit, AcademicYear = "2026/2027", Title = "Tarefa com anexo", Instructions = "Responda com um ficheiro", DueAtUtc = DateTime.UtcNow.AddDays(1) }), HttpStatusCode.Created);
            var id = task.GetProperty("id").GetInt32();
            using (var file = Upload(1, Guid.NewGuid())) await AcademicCourseTests.Read(await client.PostAsync($"/api/v1/coursework/{id}/file", file));
            await AcademicCourseTests.Read(await client.PostAsJsonAsync($"/api/v1/coursework/{id}/publish", new { RowVersion = 2 }));
            using (var forbiddenChange = Upload(3, Guid.NewGuid())) Assert.Equal(HttpStatusCode.Conflict, (await client.PostAsync($"/api/v1/coursework/{id}/file", forbiddenChange)).StatusCode);
            await AcademicCourseTests.Login(client, "student-a@example.test"); var studentToken = client.DefaultRequestHeaders.Authorization;
            Assert.Equal(HttpStatusCode.OK, (await client.GetAsync($"/api/v1/coursework/{id}/file")).StatusCode);
            await AcademicCourseTests.Read(await client.PutAsJsonAsync($"/api/v1/coursework/{id}/submission", new { RowVersion = (long?)null, Text = "" }));
            var firstKey = Guid.NewGuid();
            using (var file = Upload(1, firstKey)) await AcademicCourseTests.Read(await client.PostAsync($"/api/v1/coursework/{id}/submission/file", file));
            using (var repeat = Upload(1, firstKey)) await AcademicCourseTests.Read(await client.PostAsync($"/api/v1/coursework/{id}/submission/file", repeat));
            client.DefaultRequestHeaders.Authorization = teacherToken;
            Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync($"/api/v1/coursework/{id}/submissions/{ids.Student}/file")).StatusCode);
            client.DefaultRequestHeaders.Authorization = studentToken;
            using (var file = Upload(2, Guid.NewGuid(), "%PDF-1.7\nResposta corrigida\n%%EOF"u8.ToArray())) await AcademicCourseTests.Read(await client.PostAsync($"/api/v1/coursework/{id}/submission/file", file));
            using (var oldRetry = Upload(1, firstKey)) Assert.Equal(HttpStatusCode.Conflict, (await client.PostAsync($"/api/v1/coursework/{id}/submission/file", oldRetry)).StatusCode);
            await AcademicCourseTests.Read(await client.PostAsJsonAsync($"/api/v1/coursework/{id}/submission/submit", new { RowVersion = 3, ClientId = Guid.NewGuid() }));
            using (var file = Upload(4, Guid.NewGuid())) Assert.Equal(HttpStatusCode.Conflict, (await client.PostAsync($"/api/v1/coursework/{id}/submission/file", file)).StatusCode);
            client.DefaultRequestHeaders.Authorization = teacherToken;
            using var submitted = await client.GetAsync($"/api/v1/coursework/{id}/submissions/{ids.Student}/file");
            Assert.Equal(HttpStatusCode.OK, submitted.StatusCode);
            Assert.Equal("%PDF-1.7\nResposta corrigida\n%%EOF"u8.ToArray(), await submitted.Content.ReadAsByteArrayAsync());
            Assert.Equal(2, Directory.GetFiles(root).Length); // Replaced draft file was removed after commit.
            using (var maintenance = configured.Services.CreateScope())
            {
                foreach (var file in Directory.GetFiles(root)) File.SetLastWriteTimeUtc(file, DateTime.UtcNow.AddDays(-3));
                Assert.Equal(0, await maintenance.ServiceProvider.GetRequiredService<LearningFileCleanup>().RunOnceAsync(default));
            }
            await AcademicCourseTests.Login(client, "student-b@example.test");
            Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync($"/api/v1/coursework/{id}/file")).StatusCode);
            Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync($"/api/v1/coursework/{id}/submissions/{ids.Student}/file")).StatusCode);
            if (connection is not null)
            {
                using var owner = configured.CreateClient(); owner.DefaultRequestHeaders.Authorization = teacherToken;
                using var student = configured.CreateClient(); student.DefaultRequestHeaders.Authorization = studentToken;
                long used;
                using (var scope = configured.Services.CreateScope()) used = await scope.ServiceProvider.GetRequiredService<ILearningFileUsageDirectory>().UsageAsync(factory.InstitutionA, default) + await scope.ServiceProvider.GetRequiredService<ICourseworkFileUsageDirectory>().UsageAsync(factory.InstitutionA, default);
                async Task<int> CreateMaterial()
                {
                    var m = await AcademicCourseTests.Read(await owner.PostAsJsonAsync("/api/v1/learning/materials", new { ClientId = Guid.NewGuid(), CourseId = ids.Course, ClassId = ids.Class, UnitId = unit, AcademicYear = "2026/2027", Title = "Reserva para teste conjunto", Content = "Texto", IsPublished = false }), HttpStatusCode.Created);
                    return m.GetProperty("id").GetInt32();
                }
                var tenMb = new byte[10 * 1024 * 1024]; LearningMaterialFilesHttpTests.Pdf.CopyTo(tenMb, 0);
                for (var n = 0; n < 9; n++)
                {
                    var material = await CreateMaterial();
                    using var part = Upload(1, Guid.NewGuid(), n == 0 ? tenMb[..(tenMb.Length - (int)used)] : tenMb);
                    Assert.Equal(HttpStatusCode.OK, (await owner.PostAsync($"/api/v1/learning/materials/{material}/file", part)).StatusCode);
                }
                var candidateMaterial = await CreateMaterial();
                var candidate = await AcademicCourseTests.Read(await owner.PostAsJsonAsync("/api/v1/coursework", new { ClientId = Guid.NewGuid(), CourseId = ids.Course, ClassId = ids.Class, UnitId = unit, AcademicYear = "2026/2027", Title = "Concorrência de anexos", Instructions = "Entregue um ficheiro", DueAtUtc = DateTime.UtcNow.AddDays(1) }), HttpStatusCode.Created);
                var candidateId = candidate.GetProperty("id").GetInt32();
                await AcademicCourseTests.Read(await owner.PostAsJsonAsync($"/api/v1/coursework/{candidateId}/publish", new { RowVersion = 1 }));
                await AcademicCourseTests.Read(await student.PutAsJsonAsync($"/api/v1/coursework/{candidateId}/submission", new { RowVersion = (long?)null, Text = "" }));
                using var materialPart = Upload(1, Guid.NewGuid(), tenMb); using var answerPart = Upload(1, Guid.NewGuid(), tenMb);
                var concurrent = await Task.WhenAll(owner.PostAsync($"/api/v1/learning/materials/{candidateMaterial}/file", materialPart), student.PostAsync($"/api/v1/coursework/{candidateId}/submission/file", answerPart));
                Assert.Single(concurrent, x => x.StatusCode == HttpStatusCode.OK); Assert.Single(concurrent, x => x.StatusCode == HttpStatusCode.Conflict);
                using var final = configured.Services.CreateScope();
                var total = await final.ServiceProvider.GetRequiredService<ILearningFileUsageDirectory>().UsageAsync(factory.InstitutionA, default) + await final.ServiceProvider.GetRequiredService<ICourseworkFileUsageDirectory>().UsageAsync(factory.InstitutionA, default);
                Assert.Equal(100L * 1024 * 1024, total);
            }
        }
        finally
        {
            var absolute = Path.GetFullPath(root);
            if (Path.GetDirectoryName(absolute) != Path.TrimEndingDirectorySeparator(Path.GetFullPath(Path.GetTempPath())) || !Path.GetFileName(absolute).StartsWith("schoolgether-coursework-files-", StringComparison.Ordinal)) throw new InvalidOperationException("UnsafeTestCleanup");
            if (Directory.Exists(absolute)) Directory.Delete(absolute, true);
        }
    }
    static MultipartFormDataContent Upload(long version, Guid key, byte[]? bytes = null)
    {
        var form = new MultipartFormDataContent(); form.Add(new StringContent(version.ToString()), "rowVersion"); form.Add(new StringContent(key.ToString()), "clientId"); form.Add(new ByteArrayContent(bytes ?? LearningMaterialFilesHttpTests.Pdf), "file", "resposta.pdf"); return form;
    }
}
