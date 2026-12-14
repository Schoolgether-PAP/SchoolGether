namespace SchoolGether.Api.IntegrationTests;
public sealed class MySqlCourseworkFilterTests
{
    [MySqlFact] public Task Title_states_and_paging_preserve_authorization_with_mysql() => CourseworkClassFilterHttpTests.VerifyAsync(Environment.GetEnvironmentVariable("SCHOOLGETHER_TEST_MYSQL"));
}
