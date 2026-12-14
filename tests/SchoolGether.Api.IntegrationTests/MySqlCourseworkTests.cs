namespace SchoolGether.Api.IntegrationTests;
public sealed class MySqlCourseworkTests
{
    [MySqlFact] public Task Migration_context_submission_and_private_feedback_work_with_mysql() => CourseworkFlowHttpTests.VerifyAsync(Environment.GetEnvironmentVariable("SCHOOLGETHER_TEST_MYSQL"));
}
public sealed class MySqlCourseworkFilesTests
{
    [MySqlFact] public Task Files_replacement_submission_and_shared_quota_work_with_mysql() => CourseworkFilesHttpTests.VerifyAsync(Environment.GetEnvironmentVariable("SCHOOLGETHER_TEST_MYSQL"));
}
