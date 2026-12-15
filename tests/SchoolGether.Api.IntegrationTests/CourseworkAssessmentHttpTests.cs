using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SchoolGether.Infrastructure.Persistence;

namespace SchoolGether.Api.IntegrationTests;

public sealed class CourseworkAssessmentHttpTests
{
    [Fact]
    public Task Custom_scale_assessment_preserves_delivery_zero_feedback_and_authorization() => VerifyAsync(null);

    internal static async Task VerifyAsync(string? connection)
    {
        await using var factory = new IdentityFactory(mySqlConnectionString: connection,migrationTarget:connection is null ? null : "20261208201107_CourseworkFiles"); await factory.SeedAsync(); using var client = factory.CreateClient();
        var ids = await AcademicEnrolmentTests.Setup(factory, client);
        int teacher, unit;
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<SchoolGetherDbContext>();
            teacher = await db.Users.Where(x => x.Email == "teacher-a@example.test").Select(x => x.Id).SingleAsync();
            unit = await db.ClassUnits.IgnoreQueryFilters().Where(x => x.ClassId == ids.Class).Select(x => x.UnitId).SingleAsync();
            if(connection is not null)
            {
                var now=DateTime.UtcNow;var key=Guid.NewGuid();var hash=new string('A',64);var fileKey=new string('B',32);
                await db.Database.ExecuteSqlInterpolatedAsync($"INSERT INTO coursework_task (institution_id,teacher_id,client_id,course_id,class_id,unit_id,academic_year,title,instructions,due_at_utc,create_hash,is_published,is_archived,row_version,created_at,file_key,file_name,file_content_type,file_size,file_hash,file_client_id) VALUES ({factory.InstitutionA},{teacher},{key},{ids.Course},{ids.Class},{unit},{"2026/2027"},{"Tarefa anterior"},{"Enunciado anterior"},{now},{hash},{true},{true},{4},{now},{fileKey},{"anterior.pdf"},{"application/pdf"},{42L},{hash},{Guid.NewGuid()})");
                var legacyId=(await db.Database.SqlQuery<int>($"SELECT id AS Value FROM coursework_task WHERE client_id={key}").ToArrayAsync()).Single();
                await db.Database.ExecuteSqlInterpolatedAsync($"INSERT INTO coursework_submission (institution_id,task_id,student_id,text,submitted_at,submit_client_id,is_late,feedback,row_version,created_at) VALUES ({factory.InstitutionA},{legacyId},{ids.Student},{"Resposta anterior"},{now},{Guid.NewGuid()},{false},{"Comentário anterior"},{3},{now})");
                await db.Database.MigrateAsync();
                var legacyTask=await db.CourseworkTasks.IgnoreQueryFilters().SingleAsync(x=>x.Id==legacyId);var legacy=await db.CourseworkSubmissions.IgnoreQueryFilters().SingleAsync(x=>x.TaskId==legacyId);
                Assert.Null(legacyTask.Scale);Assert.Equal(fileKey,legacyTask.FileKey);Assert.Equal(4,legacyTask.RowVersion);Assert.Equal("Resposta anterior",legacy.Text);Assert.Equal("Comentário anterior",legacy.Feedback);Assert.NotNull(legacy.SubmittedAt);Assert.Null(legacy.AssessmentNumber);Assert.Equal(3,legacy.RowVersion);
            }
        }
        var enrolment = await AcademicCourseTests.Read(await client.PostAsJsonAsync(AcademicEnrolmentTests.Route(ids.Course, ids.Class), new { ClientId = Guid.NewGuid(), StudentId = ids.Student }), HttpStatusCode.Created);
        await AcademicCourseTests.Read(await client.PostAsJsonAsync(AcademicAssignmentTests.Route(ids.Course, ids.Class), new { ClientId = Guid.NewGuid(), TeacherId = teacher, UnitId = unit }), HttpStatusCode.Created);
        await AcademicCourseTests.Login(client, "teacher-a@example.test"); var teacherAuth = client.DefaultRequestHeaders.Authorization;
        var create = new { ClientId = Guid.NewGuid(), CourseId = ids.Course, ClassId = ids.Class, UnitId = unit, AcademicYear = "2026/2027", Title = "Exercício", Instructions = "Responda", DueAtUtc = new DateTime(2020, 1, 1, 0, 0, 0, DateTimeKind.Utc) };
        var created = await AcademicCourseTests.Read(await client.PostAsJsonAsync("/api/v1/coursework", create), HttpStatusCode.Created);
        var taskId = created.GetProperty("id").GetInt32();
        var root=$"/api/v1/coursework/{taskId}";
        await AcademicCourseTests.Read(await client.PutAsJsonAsync(root+"/assessment-scale",new{RowVersion=1,Scale=new{Kind="Numeric",Name="Valores",Minimum=0m,Maximum=20m,DecimalPlaces=1}}));
        await AcademicCourseTests.Read(await client.PostAsJsonAsync(root+"/publish",new{RowVersion=2}));
        Assert.Equal(HttpStatusCode.Conflict,(await client.PutAsJsonAsync(root+"/assessment-scale",new{RowVersion=3,Scale=(object?)null})).StatusCode);
        await AcademicCourseTests.Login(client,"student-a@example.test"); var studentAuth=client.DefaultRequestHeaders.Authorization;
        var saved=await AcademicCourseTests.Read(await client.PutAsJsonAsync(root+"/submission",new{RowVersion=(long?)null,Text="Resposta privada"}));
        client.DefaultRequestHeaders.Authorization=teacherAuth;
        var assessment=root+$"/submissions/{ids.Student}/assessment";
        Assert.Equal(HttpStatusCode.Conflict,(await client.PutAsJsonAsync(assessment,new{RowVersion=1,Number=0m,Label=(string?)null,Feedback=(string?)null})).StatusCode);
        client.DefaultRequestHeaders.Authorization=studentAuth;
        await AcademicCourseTests.Read(await client.PostAsJsonAsync(root+"/submission/submit",new{RowVersion=1,ClientId=Guid.NewGuid()}));
        Assert.Equal(HttpStatusCode.Forbidden,(await client.PutAsJsonAsync(assessment,new{RowVersion=2,Number=20m,Label=(string?)null,Feedback=(string?)null})).StatusCode);
        client.DefaultRequestHeaders.Authorization=teacherAuth;
        Assert.Equal(HttpStatusCode.BadRequest,(await client.PutAsJsonAsync(assessment,new{RowVersion=2,Number=20.12m,Label=(string?)null,Feedback=(string?)null})).StatusCode);
        var graded=await AcademicCourseTests.Read(await client.PutAsJsonAsync(assessment,new{RowVersion=2,Number=0m,Label=(string?)null,Feedback="Revê os objetivos"}));
        Assert.Equal(0m,graded.GetProperty("assessmentNumber").GetDecimal()); Assert.Equal("Resposta privada",graded.GetProperty("text").GetString());
        Assert.Equal(HttpStatusCode.Conflict,(await client.PutAsJsonAsync(assessment,new{RowVersion=2,Number=20m,Label=(string?)null,Feedback=(string?)null})).StatusCode);
        await AcademicCourseTests.Read(await client.PutAsJsonAsync(root+$"/submissions/{ids.Student}/feedback",new{RowVersion=3,Text="Cliente anterior"}));
        client.DefaultRequestHeaders.Authorization=studentAuth;
        var own=await AcademicCourseTests.Read(await client.GetAsync(root+"/submission")); Assert.Equal(0m,own.GetProperty("assessmentNumber").GetDecimal()); Assert.Equal("Cliente anterior",own.GetProperty("feedback").GetString());
        var assessedList = await AcademicCourseTests.Read(await client.GetAsync("/api/v1/coursework?academicYear=2026%2F2027&status=submitted"));
        Assert.Equal("assessed", assessedList.GetProperty("items")[0].GetProperty("studentStatus").GetString());
        Assert.Equal("Valores",(await AcademicCourseTests.Read(await client.GetAsync(root))).GetProperty("scale").GetProperty("name").GetString());
        await AcademicCourseTests.Login(client,"student-b@example.test");Assert.Equal(HttpStatusCode.NotFound,(await client.GetAsync(root)).StatusCode);
        await AcademicCourseTests.Login(client,"admin-a@example.test");Assert.Equal(HttpStatusCode.Forbidden,(await client.PutAsJsonAsync(assessment,new{RowVersion=4,Number=20m,Label=(string?)null,Feedback=(string?)null})).StatusCode);
        client.DefaultRequestHeaders.Authorization=teacherAuth;
        var removed=await AcademicCourseTests.Read(await client.PostAsJsonAsync(assessment+"/remove",new{RowVersion=4}));Assert.Equal(System.Text.Json.JsonValueKind.Null,removed.GetProperty("assessmentNumber").ValueKind);Assert.Equal(System.Text.Json.JsonValueKind.Null,removed.GetProperty("feedback").ValueKind);
        client.DefaultRequestHeaders.Authorization = studentAuth;
        var deliveredList = await AcademicCourseTests.Read(await client.GetAsync("/api/v1/coursework?academicYear=2026%2F2027&status=submitted"));
        Assert.Equal("submitted", deliveredList.GetProperty("items")[0].GetProperty("studentStatus").GetString());
        client.DefaultRequestHeaders.Authorization = teacherAuth;
        var qualitative=await AcademicCourseTests.Read(await client.PostAsJsonAsync("/api/v1/coursework",new {ClientId=Guid.NewGuid(),create.CourseId,create.ClassId,create.UnitId,create.AcademicYear,Title="Menções",create.Instructions,create.DueAtUtc}),HttpStatusCode.Created);
        var qid=qualitative.GetProperty("id").GetInt32();var mentions=Enumerable.Range(0,20).Select(i=>new string('á',78)+i.ToString("D2")).ToArray();
        await AcademicCourseTests.Read(await client.PutAsJsonAsync($"/api/v1/coursework/{qid}/assessment-scale",new{RowVersion=1,Scale=new{Kind="Qualitative",Name="Menções",Labels=mentions}}));
        var scale=(await AcademicCourseTests.Read(await client.GetAsync($"/api/v1/coursework/{qid}"))).GetProperty("scale");Assert.Equal(20,scale.GetProperty("labels").GetArrayLength());Assert.Equal(mentions[19],scale.GetProperty("labels")[19].GetString());
        var qualitativeRoot = $"/api/v1/coursework/{qid}";
        await AcademicCourseTests.Read(await client.PostAsJsonAsync(qualitativeRoot + "/publish", new { RowVersion = 2 }));
        client.DefaultRequestHeaders.Authorization = studentAuth;
        await AcademicCourseTests.Read(await client.PutAsJsonAsync(qualitativeRoot + "/submission", new { RowVersion = (long?)null, Text = "Resposta por menções" }));
        await AcademicCourseTests.Read(await client.PostAsJsonAsync(qualitativeRoot + "/submission/submit", new { RowVersion = 1, ClientId = Guid.NewGuid() }));
        client.DefaultRequestHeaders.Authorization = teacherAuth;
        var qualitativeAssessment = qualitativeRoot + $"/submissions/{ids.Student}/assessment";
        Assert.Equal(HttpStatusCode.BadRequest, (await client.PutAsJsonAsync(qualitativeAssessment, new { RowVersion = 2, Label = "Menção inexistente" })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await client.PutAsJsonAsync(qualitativeAssessment, new { RowVersion = 2, Number = 10m })).StatusCode);
        await AcademicCourseTests.Read(await client.PutAsJsonAsync(qualitativeAssessment, new { RowVersion = 2, Label = mentions[19], Feedback = "Bom trabalho" }));
        client.DefaultRequestHeaders.Authorization = studentAuth;
        var qualitativeOwn = await AcademicCourseTests.Read(await client.GetAsync(qualitativeRoot + "/submission"));
        Assert.Equal(mentions[19], qualitativeOwn.GetProperty("assessmentLabel").GetString());
        Assert.Equal(System.Text.Json.JsonValueKind.Null, qualitativeOwn.GetProperty("assessmentNumber").ValueKind);
        Assert.Equal("Bom trabalho", qualitativeOwn.GetProperty("feedback").GetString());
        Assert.Equal("Resposta por menções", qualitativeOwn.GetProperty("text").GetString());
        Assert.NotNull(qualitativeOwn.GetProperty("submittedAt").GetString());
    }
}
