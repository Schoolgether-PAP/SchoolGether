using SchoolGether.ApiClient.Identity;
using SchoolGether.Contracts.Learning;
using SchoolGether.Web.Identity;
using SchoolGether.Web.Learning;

namespace SchoolGether.Web.Tests;

public sealed class AccountChangeGuardTests
{
    [Fact]
    public async Task BusyWorkBlocksAndDirtyWorkRequiresDiscardConfirmation()
    {
        var js = new TestJsRuntime { Confirm = false };
        var session = new IdentitySession(new IdentityApiClient(new HttpClient()), new MemoryRefreshTokenStore(), TimeProvider.System);
        var plans = new PendingLearningCreation<CreateLessonPlanRequest>(session);
        var materials = new PendingLearningCreation<CreateLearningMaterialRequest>(session);
        var guard = new AccountChangeGuard(js, plans, materials);
        var busy = true;
        var dirty = true;
        using var registration = guard.Register(() => (busy, dirty));
        Assert.False(await guard.CanChangeAsync());
        busy = false;
        Assert.False(await guard.CanChangeAsync());
        js.Confirm = true;
        Assert.True(await guard.CanChangeAsync());
    }
}
