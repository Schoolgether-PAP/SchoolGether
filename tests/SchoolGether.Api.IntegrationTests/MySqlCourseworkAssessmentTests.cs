namespace SchoolGether.Api.IntegrationTests;
public sealed class MySqlCourseworkAssessmentTests
{
    [MySqlFact] public Task Migration_preserves_legacy_submissions_and_assessments_roundtrip()=>CourseworkAssessmentHttpTests.VerifyAsync(Environment.GetEnvironmentVariable("SCHOOLGETHER_TEST_MYSQL"));
}
