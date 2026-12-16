using System.Collections;
using System.Reflection;
using Microsoft.AspNetCore.Components.Forms;
using SchoolGether.Web.Learning;

namespace SchoolGether.Web.Tests;
public sealed partial class LearningWorkspaceTests
{
    [Fact]
    public async Task Uncertain_plan_creation_keeps_document_bytes_and_key_across_component_recreation()
    {
        using var fixture = new WorkspaceFixture(typeof(LessonPlans)); await fixture.SignIn();
        var component = await fixture.Open(); await Call(component, "New"); Set(component,"filesEnabled",true); Set(component,"contextKey","1:2:3"); Set(component,"title","Documentos");
        await (Task)typeof(LessonPlans).GetMethod("ChooseDocuments", BindingFlags.NonPublic | BindingFlags.Instance)!.Invoke(component,[new InputFileChangeEventArgs([new BrowserFile()])])!;
        fixture.LoseCreateResponse=true; await Call(component,"Save");
        Assert.False(await fixture.Guard.CanChangeAsync());
        ((IDisposable)component).Dispose(); component=await fixture.Open();
        Assert.Single(Get<IList>(component,"documents").Cast<object>());
        fixture.LoseCreateResponse=false; await Call(component,"Save");
        Assert.Equal(2,fixture.Creates.Count);
        var request=typeof(LessonPlans).GetProperty("pending", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(component);
        Assert.Null(request);
        Assert.All(fixture.Creates, body=>Assert.Contains("%PDF-one",body));
        using var first=System.Text.Json.JsonDocument.Parse(fixture.Creates[0].Split("\r\n\r\n")[1].Split("\r\n--")[0]);
        Assert.Contains(first.RootElement.GetProperty("clientId").GetGuid().ToString(),fixture.Creates[1]);
        ((IDisposable)component).Dispose();
    }
    [Fact]
    public async Task Plan_document_drafts_can_be_replaced_removed_and_preserved_after_invalid_selection()
    {
        using var fixture = new WorkspaceFixture(typeof(LessonPlans)); await fixture.SignIn();
        var component = await fixture.Open(); await Call(component, "New");
        var choose = typeof(LessonPlans).GetMethod("ChooseDocuments", BindingFlags.NonPublic | BindingFlags.Instance);
        Assert.NotNull(choose);
        Set(component, "filesEnabled", true);
        async Task Choose(params IBrowserFile[] files) => await (Task)choose.Invoke(component, [new InputFileChangeEventArgs(files)])!;
        await Choose(new BrowserFile(), new BrowserFile());
        Assert.Equal(2, Get<IList>(component, "documents").Count);
        await Choose(new BrowserFile());
        Assert.Single(Get<IList>(component, "documents").Cast<object>());
        await Choose(Enumerable.Range(0, 6).Select(_ => new BrowserFile()).ToArray());
        Assert.Single(Get<IList>(component, "documents").Cast<object>());
        typeof(LessonPlans).GetMethod("RemoveDocument", BindingFlags.NonPublic | BindingFlags.Instance)!.Invoke(component, [0]);
        Assert.Empty(Get<IList>(component, "documents").Cast<object>());
        ((IDisposable)component).Dispose();
    }
}
