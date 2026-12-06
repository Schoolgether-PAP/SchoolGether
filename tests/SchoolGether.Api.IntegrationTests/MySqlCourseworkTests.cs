namespace SchoolGether.Api.IntegrationTests;
public sealed class MySqlCourseworkTests
{
    [MySqlFact] public Task Migration_context_submission_and_private_feedback_work_with_mysql() => CourseworkFlowHttpTests.VerifyAsync(Environment.GetEnvironmentVariable("SCHOOLGETHER_TEST_MYSQL"));
}
