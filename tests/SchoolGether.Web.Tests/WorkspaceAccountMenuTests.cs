using System.Reflection;
using Microsoft.AspNetCore.Components;
using SchoolGether.Web.Layout;

namespace SchoolGether.Web.Tests;

public sealed class WorkspaceAccountMenuTests
{
    [Fact]
    public void Opening_settings_closes_profile_and_toggling_again_closes_settings()
    {
        var menu = CreateMenu();
        Call(menu, "ToggleProfile");
        Assert.True(IsOpen(menu, "profileOpen"));
        Call(menu, "ToggleSettings");
        Assert.False(IsOpen(menu, "profileOpen"));
        Assert.True(IsOpen(menu, "settingsOpen"));
        Call(menu, "ToggleSettings");
        Assert.False(IsOpen(menu, "settingsOpen"));
    }

    [Fact]
    public async Task Profile_action_closes_the_menu_and_calls_the_owning_workspace()
    {
        var calls = 0;
        var menu = CreateMenu();
        Set(menu, "ProfileRequested", EventCallback.Factory.Create(new object(), () => calls++));
        Call(menu, "ToggleProfile");
        await (Task)Call(menu, "OpenProfileAsync")!;
        Assert.Equal(1, calls);
        Assert.False(IsOpen(menu, "profileOpen"));
    }

    [Fact]
    public async Task Sign_out_preserves_busy_guard_then_calls_the_existing_session_callback()
    {
        var calls = 0;
        var menu = CreateMenu();
        Set(menu, "Busy", true);
        Set(menu, "SignOut", EventCallback.Factory.Create(new object(), () => calls++));
        await (Task)Call(menu, "SignOutAsync")!;
        Assert.Equal(0, calls);
        Set(menu, "Busy", false);
        Call(menu, "ToggleProfile");
        await (Task)Call(menu, "SignOutAsync")!;
        Assert.Equal(1, calls);
        Assert.False(IsOpen(menu, "profileOpen"));
    }

    private static WorkspaceAccountMenu CreateMenu()
    {
        var menu = new WorkspaceAccountMenu();
        var session = new SchoolGether.ApiClient.Identity.IdentitySession(
            new SchoolGether.ApiClient.Identity.IdentityApiClient(new HttpClient()),
            new SchoolGether.ApiClient.Identity.MemoryRefreshTokenStore(), TimeProvider.System);
        var guard = new SchoolGether.Web.Identity.AccountChangeGuard(new TestJsRuntime(),
            new SchoolGether.Web.Learning.PendingLearningCreation<SchoolGether.Contracts.Learning.CreateLessonPlanRequest>(session),
            new SchoolGether.Web.Learning.PendingLearningCreation<SchoolGether.Contracts.Learning.CreateLearningMaterialRequest>(session));
        typeof(WorkspaceAccountMenu).GetProperty("AccountGuard", BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(menu, guard);
        return menu;
    }
    private static void Set(object target, string property, object value) => target.GetType().GetProperty(property)!.SetValue(target, value);
    private static object? Call(object target, string method) => target.GetType().GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(target, null);
    private static bool IsOpen(object target, string field) => (bool)target.GetType().GetField(field, BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(target)!;
}
