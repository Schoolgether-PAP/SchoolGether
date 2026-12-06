using Microsoft.JSInterop;

namespace SchoolGether.Web.Identity;

public sealed class AccountChangeGuard(IJSRuntime js, SchoolGether.Web.Learning.PendingLearningCreation<SchoolGether.Contracts.Learning.CreateLessonPlanRequest> plans, SchoolGether.Web.Learning.PendingLearningCreation<SchoolGether.Contracts.Learning.CreateLearningMaterialRequest> materials)
{
    private readonly List<Func<(bool Busy, bool Dirty)>> checks = [];
    public IDisposable Register(Func<(bool Busy, bool Dirty)> state)
    {
        checks.Add(state);
        return new Registration(() => checks.Remove(state));
    }
    public async Task<bool> CanChangeAsync()
    {
        var states = checks.Select(check => check()).ToArray();
        if (plans.Request is not null || materials.Request is not null || states.Any(state => state.Busy)) return false;
        return !states.Any(state => state.Dirty)
            || await js.InvokeAsync<bool>("confirm", UiMessages.Get("AccountDiscardConfirm"));
    }
    private sealed class Registration(Action remove) : IDisposable
    {
        public void Dispose() => remove();
    }
}
