using System.Reflection;
using SchoolGether.Infrastructure.Persistence;

namespace SchoolGether.Api.IntegrationTests;

public sealed class ConversationLockSqlTests
{
    [Theory]
    [InlineData("8.0.11-TiDB-v8.5.3", "FOR UPDATE")]
    [InlineData("8.0.44", "FOR SHARE")]
    public void Authorization_reads_use_supported_real_locks_without_changing_parameters(string version, string expected)
    {
        // Keep this infrastructure implementation internal, as with the directory itself.
        var type = typeof(SchoolGetherDbContext).Assembly.GetType("SchoolGether.Infrastructure.Academic.ConversationLockSql");
        Assert.NotNull(type);
        var method = type.GetMethod("ForServer", BindingFlags.Static | BindingFlags.NonPublic)!;
        FormattableString query = $"SELECT id AS Value FROM institution WHERE id={42} FOR SHARE";
        var result = (FormattableString)method.Invoke(null, [query, version])!;
        Assert.EndsWith(expected, result.Format);
        Assert.Equal(query.GetArguments(), result.GetArguments());
    }
}
