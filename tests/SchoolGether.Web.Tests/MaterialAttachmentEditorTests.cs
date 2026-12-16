using System.Text.Json;
using SchoolGether.Contracts.Learning;
using SchoolGether.Web.Learning;
namespace SchoolGether.Web.Tests;
public sealed partial class LearningWorkspaceTests
{
    [Fact]
    public async Task Material_attachment_prepares_a_private_draft_and_keeps_the_editor_open()
    {
        using var f = new WorkspaceFixture(typeof(TeachingMaterials));
        await f.SignIn(); var c = await f.Open();
        await Call(c, "New"); Set(c, "contextKey", "1:2:3"); Set(c, "title", "Ficha"); Set(c, "published", true);
        await Call(c, "PrepareAttachment");
        Assert.True(Get<bool>(c, "editing"));
        Assert.NotNull(Get<LearningMaterialResponse?>(c, "selected"));
        Assert.False(JsonDocument.Parse(Assert.Single(f.Creates)).RootElement.GetProperty("isPublished").GetBoolean());
        ((IDisposable)c).Dispose();
    }
}
