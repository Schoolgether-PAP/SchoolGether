using System.Net;

namespace SchoolGether.Api.IntegrationTests;

public sealed class CourseworkHttpTests
{
    [Fact]
    public async Task Teacher_can_list_coursework_for_an_academic_year()
    {
        await using var factory = new IdentityFactory();
        await factory.SeedAsync();
        using var client = factory.CreateClient();
        await AcademicCourseTests.Login(client, "teacher-a@example.test");
        var response = await client.GetAsync("/api/v1/coursework?academicYear=2026%2F2027&page=1&pageSize=30");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }
}
