namespace SchoolGether.Api.IntegrationTests;
public sealed class MySqlConversationTests
{
    [MySqlFact] public Task Migration_isolation_search_revocation_race_and_independent_writes_work_with_mysql() => ConversationHttpTests.VerifyAsync(Environment.GetEnvironmentVariable("SCHOOLGETHER_TEST_MYSQL"),interleave:true,parallel:true);
}
