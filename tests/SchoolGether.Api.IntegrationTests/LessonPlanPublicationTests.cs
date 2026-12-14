using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SchoolGether.Infrastructure.Persistence;
namespace SchoolGether.Api.IntegrationTests;
public sealed class LessonPlanPublicationTests
{
 [Fact]
 public async Task Publication_filters_before_pagination_and_student_context_and_legacy_updates_are_enforced()
 {
  await using var f = new IdentityFactory(); await f.SeedAsync(); using var c=f.CreateClient();
  var ids=await AcademicEnrolmentTests.Setup(f,c); int teacher, unit;
  using(var scope=f.Services.CreateScope()) { var db=scope.ServiceProvider.GetRequiredService<SchoolGetherDbContext>(); teacher=await db.Users.Where(x=>x.Email=="teacher-a@example.test").Select(x=>x.Id).SingleAsync(); unit=await db.ClassUnits.IgnoreQueryFilters().Where(x=>x.ClassId==ids.Class).Select(x=>x.UnitId).SingleAsync(); }
  await AcademicCourseTests.Read(await c.PostAsJsonAsync(AcademicAssignmentTests.Route(ids.Course,ids.Class),new {ClientId=Guid.NewGuid(),TeacherId=teacher,UnitId=unit}),HttpStatusCode.Created);
  var enrolment=await AcademicCourseTests.Read(await c.PostAsJsonAsync(AcademicEnrolmentTests.Route(ids.Course,ids.Class),new {ClientId=Guid.NewGuid(),StudentId=ids.Student}),HttpStatusCode.Created);
  await AcademicCourseTests.Login(c,"teacher-a@example.test");
  const string path="/api/v1/learning/lesson-plans";
  var privatePlan=await AcademicCourseTests.Read(await c.PostAsJsonAsync(path,new {ClientId=Guid.NewGuid(),CourseId=ids.Course,ClassId=ids.Class,UnitId=unit,AcademicYear="2026/2027",Title="Privada",Date="2026-11-25"}),HttpStatusCode.Created);
  Assert.False(privatePlan.GetProperty("isPublished").GetBoolean());
  var publicPlan=await AcademicCourseTests.Read(await c.PostAsJsonAsync(path,new {ClientId=Guid.NewGuid(),CourseId=ids.Course,ClassId=ids.Class,UnitId=unit,AcademicYear="2026/2027",Title="Publicada",Date="2026-11-26",Content="Fotossíntese",IsPublished=true}),HttpStatusCode.Created);
  var id=publicPlan.GetProperty("id").GetInt32();
  var filtered=await AcademicCourseTests.Read(await c.GetAsync(path+"?academicYear=2026%2F2027&pageSize=1&search=FOTOSS&isPublished=true&classId="+ids.Class+"&unitId="+unit));
  Assert.Equal(1,filtered.GetProperty("total").GetInt32()); Assert.Equal(id,filtered.GetProperty("items")[0].GetProperty("id").GetInt32());
  Assert.Equal(0,(await AcademicCourseTests.Read(await c.GetAsync(path+"?academicYear=2026%2F2027&classId=2147483647"))).GetProperty("total").GetInt32());
  var legacy=await AcademicCourseTests.Read(await c.PutAsJsonAsync(path+"/"+id,new {RowVersion=1,Title="Revista",Date="2026-11-26",Content="Novo conteúdo"})); Assert.True(legacy.GetProperty("isPublished").GetBoolean());
  await AcademicCourseTests.Login(c,"student-a@example.test");
  Assert.Equal(1,(await AcademicCourseTests.Read(await c.GetAsync(path+"?academicYear=2026%2F2027"))).GetProperty("total").GetInt32());
  Assert.Equal("Novo conteúdo",(await AcademicCourseTests.Read(await c.GetAsync(path+"/"+id))).GetProperty("content").GetString());
  Assert.Equal(HttpStatusCode.NotFound,(await c.GetAsync(path+"/"+privatePlan.GetProperty("id").GetInt32())).StatusCode);
  Assert.Equal(HttpStatusCode.Forbidden,(await c.PutAsJsonAsync(path+"/"+id,new {RowVersion=2,Title="Ataque",Date="2026-11-26",IsPublished=false})).StatusCode);
  Assert.Equal(HttpStatusCode.Forbidden,(await c.PostAsJsonAsync(path+"/"+id+"/archive",new {RowVersion=2})).StatusCode);
  await AcademicCourseTests.Login(c,"student-b@example.test"); Assert.Empty((await AcademicCourseTests.Read(await c.GetAsync(path+"?academicYear=2026%2F2027"))).GetProperty("items").EnumerateArray()); Assert.Equal(HttpStatusCode.NotFound,(await c.GetAsync(path+"/"+id)).StatusCode);
  await AcademicCourseTests.Login(c,"teacher-a@example.test");
  await AcademicCourseTests.Read(await c.PutAsJsonAsync(path+"/"+id,new {RowVersion=2,Title="Retirada",Date="2026-11-26",IsPublished=false}));
  Assert.Equal(HttpStatusCode.Conflict,(await c.PutAsJsonAsync(path+"/"+id,new {RowVersion=2,Title="Antiga",Date="2026-11-26",IsPublished=true})).StatusCode);
  await AcademicCourseTests.Login(c,"student-a@example.test"); Assert.Equal(HttpStatusCode.NotFound,(await c.GetAsync(path+"/"+id)).StatusCode);
  await AcademicCourseTests.Login(c,"teacher-a@example.test"); await AcademicCourseTests.Read(await c.PutAsJsonAsync(path+"/"+id,new {RowVersion=3,Title="Republicada",Date="2026-11-26",IsPublished=true}));
  await AcademicCourseTests.Login(c,"admin-a@example.test"); await AcademicCourseTests.Read(await c.PostAsJsonAsync(AcademicEnrolmentTests.Route(ids.Course,ids.Class)+"/"+enrolment.GetProperty("id").GetInt32()+"/cancel",new {RowVersion=1})); Assert.Equal(HttpStatusCode.Forbidden,(await c.GetAsync(path+"/"+id)).StatusCode);
  await AcademicCourseTests.Login(c,"student-a@example.test"); Assert.Equal(HttpStatusCode.NotFound,(await c.GetAsync(path+"/"+id)).StatusCode);
 }
}
