namespace SchoolGether.Api.IntegrationTests;

public sealed class MySqlLearningMaterialTests
{
    [MySqlFact]
    public Task Migration_isolation_publication_and_revocation_work_with_mysql()
        => LearningMaterialsHttpTests.VerifyAsync(Environment.GetEnvironmentVariable("SCHOOLGETHER_TEST_MYSQL"));
}

public sealed class MySqlLearningMaterialFileTests
{
    [MySqlFact]
    public Task Private_files_use_the_migrated_mysql_model()
        => LearningMaterialFilesHttpTests.VerifyAsync(Environment.GetEnvironmentVariable("SCHOOLGETHER_TEST_MYSQL"));
}
