using Microsoft.Extensions.Configuration;
using SchoolGether.Api.Learning;

namespace SchoolGether.Api.IntegrationTests;

public sealed class LearningFileLocationTests
{
    [Fact]
    public void Explicit_hosting_mode_resolves_outside_both_application_and_public_roots()
    {
        var application = Path.Combine(Path.GetTempPath(), "hosting-location-test", "wwwroot");
        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        { ["LearningFiles:Enabled"] = "true", ["LearningFiles:UseHostingPrivateFolder"] = "true" }).Build();
        LearningFileLocation.Configure(config, application, Path.Combine(application, "wwwroot"));
        Assert.Equal(Path.GetFullPath(Path.Combine(application, "..", "private", "learning-files")), config["LearningFiles:Root"]);
        config["LearningFiles:Root"] = Path.Combine(application, "uploads");
        Assert.Throws<InvalidOperationException>(() => LearningFileLocation.Configure(config, application, Path.Combine(application, "wwwroot")));
    }

    [Fact]
    public void Missing_explicit_location_still_fails_closed_when_uploads_are_enabled()
    {
        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        { ["LearningFiles:Enabled"] = "true" }).Build();
        Assert.Throws<InvalidOperationException>(() => LearningFileLocation.Configure(config, Path.GetTempPath(), Path.Combine(Path.GetTempPath(), "wwwroot")));
    }
}
