using System.Globalization;
using System.Net;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Routing;
using Microsoft.JSInterop;
using SchoolGether.ApiClient.Calendar;
using SchoolGether.ApiClient.Identity;
using SchoolGether.Contracts.Calendar;
using SchoolGether.Web.Identity;
using SchoolGether.Web.Layout;

namespace SchoolGether.Web.Calendar;

public partial class SchoolCalendar
{
    [Parameter] public int? InitialEventId { get; set; }
    [Inject] private CalendarApiClient Api { get; set; } = default!;
    [Inject] private IdentitySession Session { get; set; } = default!;
    [Inject] private AccountChangeGuard AccountGuard { get; set; } = default!;
    [Inject] private IJSRuntime JS { get; set; } = default!;

    static readonly CultureInfo Pt = CultureInfo.GetCultureInfo("pt-PT");
    static readonly string[] States = ["Published", "Pending", "Rejected", "Cancelled"];
    static readonly string[] Weekdays = Enumerable.Range(0, 7).Select(offset => Pt.DateTimeFormat.GetAbbreviatedDayName((DayOfWeek)((offset + 1) % 7))).ToArray();
    CancellationTokenSource lifetime = new();
    IDisposable? accountGuardRegistration;
    string identity = "";
    long generation, lifecycle;
    bool busy, week, editing, conflict, hasRange;
    int filterRevision;
    string? error, notice;
    Guid draftId = Guid.NewGuid();
    readonly CalendarCreateRecovery createRecovery = new();
    CreateEventRequest? pendingCreate => createRecovery.Pending;
    UpdateEventRequest? pendingUpdate;
    PendingAction? pendingAction;
    DateTime anchor = TodayDate, day = TodayDate, start, end;
    string search = "";
    IReadOnlyList<WorkspaceFilterOption> SearchStatusOptions => States.Select(x=>new WorkspaceFilterOption(x,T(x))).ToArray();
    IReadOnlyList<WorkspaceSearchChip> SearchStatusChips => Role != "Student" && status != "Published" ? [new("status",T(status))] : [];
    Task ChangeSearchStatus(string value) => ChangeStatus(new ChangeEventArgs { Value = value });
    Task ResetSearchFilters() => ChangeSearchStatus("Published");
    IReadOnlyList<WorkspaceSearchSuggestion> SearchSuggestions => Frozen ? [] : rows.Where(MatchesSearch).Select(x=>new WorkspaceSearchSuggestion(x.Id.ToString(),x.Title,Local(x.Start).ToString("dd/MM/yyyy"),T(x.Status))).ToArray();
    bool MatchesSearch(EventResponse item) => string.IsNullOrWhiteSpace(search) || item.Title.Contains(search,StringComparison.CurrentCultureIgnoreCase) || (item.Location?.Contains(search,StringComparison.CurrentCultureIgnoreCase) ?? false);
    async Task SelectSuggestion(WorkspaceSearchSuggestion suggestion) { var item=rows.FirstOrDefault(x=>x.Id.ToString()==suggestion.Key); if(item is null || Frozen)return; day=Local(item.Start).Date; await Open(item); }
    string status = "Published", title = "", details = "", location = "";
    EventResponse? selected, viewed;
    IReadOnlyList<EventResponse> rows = Array.Empty<EventResponse>();
    DraftFields? baseline;
    sealed record DraftFields(string Title, string Details, string Location, DateTime Start, DateTime End);
    sealed record PendingAction(EventResponse Event, string Operation);
    DraftFields Fields => new(title, details, location, start, end);
    bool Dirty => editing && (conflict || Fields != baseline);
    bool Frozen => busy || pendingCreate is not null || pendingUpdate is not null || pendingAction is not null;
    string? Role => Session.Account?.Role;
    bool Allowed => Role is "Teacher" or "Student" or "InstitutionAdmin";
    string Identity => $"{Session.Account?.Id}:{Session.Account?.InstitutionId}:{Role}";
    bool Active => !lifetime.IsCancellationRequested && generation == Session.Generation && identity == Identity && Allowed;
    bool Current(long cycle) => Active && cycle == lifecycle;
    static DateTime TodayDate => CalendarLayout.Local(DateTimeOffset.UtcNow).Date;
    IReadOnlyList<DateTime> VisibleDays => CalendarLayout.Days(anchor, week);
    DateTime RangeStart => VisibleDays[0];
    DateTime RangeEnd => VisibleDays[^1].AddDays(1);
    string PeriodLabel => week ? $"{RangeStart.ToString("d MMM", Pt)} – {RangeEnd.AddDays(-1).ToString("d MMM yyyy", Pt)}" : anchor.ToString("MMMM yyyy", Pt);
    static string T(string key) => CalendarMessages.Get(key);
    static DateTime Local(DateTimeOffset value) => CalendarLayout.Local(value);
    static DateTimeOffset Utc(DateTime value) => CalendarLayout.Utc(value);
    IReadOnlyList<EventResponse> EventsOn(DateTime date) => rows.Where(item => MatchesSearch(item) && CalendarLayout.OverlapsDay(item, date)).OrderBy(item => item.Start).ThenBy(item => item.Id).ToArray();
    static string EventTime(EventResponse item, DateTime date)
    {
        var from = Local(item.Start); var to = Local(item.End);
        return $"{(from.Date < date ? T("Continued") : from.ToString("HH:mm"))} – {(to > date.AddDays(1) ? T("Continues") : to == date.AddDays(1) ? "24:00" : to.ToString("HH:mm"))}";
    }
    bool CanEdit(EventResponse item) => item.Status is "Pending" or "Published"
        && (Role == "InstitutionAdmin" || Role == "Teacher" && item.Status == "Pending" && item.CreatedBy == Session.Account?.Id);

    protected override async Task OnInitializedAsync()
    {
        accountGuardRegistration = AccountGuard.Register(() => (Frozen, Dirty));
        generation = Session.Generation; identity = Identity;
        Session.Changed += SessionChanged;
        if (Allowed) { await LoadRange(anchor, week, status, day); await OpenInitialEvent(); }
    }
    async Task OpenInitialEvent()
    {
        if (!Active || InitialEventId is not > 0) return;
        var cycle = lifecycle; busy = true;
        try
        {
            var latest = await Api.GetAsync(InitialEventId.Value, lifetime.Token);
            if (!Current(cycle)) return;
            var date = Local(latest.Start).Date;
            if (await LoadRange(date, week, "Published", date) && Current(cycle)) viewed = latest;
        }
        catch { if (Current(cycle)) error = T("Error"); }
        finally { if (Current(cycle)) busy = false; }
    }
    void SessionChanged()
    {
        if (generation == Session.Generation && identity == Identity) return;
        lifecycle++; lifetime.Cancel(); lifetime.Dispose(); lifetime = new();
        generation = Session.Generation; identity = Identity;
        rows = Array.Empty<EventResponse>(); selected = viewed = null;
        createRecovery.Confirm(); pendingUpdate = null; pendingAction = null;
        editing = conflict = busy = hasRange = false; error = notice = null; baseline = null;
        search = title = details = location = ""; start = end = default;
        anchor = day = TodayDate; status = "Published";
        _ = InvokeAsync(async () => { if (Allowed) await LoadRange(anchor, week, status, day); StateHasChanged(); });
    }

    // Keep the confirmed grid and draft until the entire candidate interval has arrived.
    async Task<bool> LoadRange(DateTime targetAnchor, bool targetWeek, string targetStatus, DateTime targetDay, bool discardEditor = false)
    {
        if (!Active) return false;
        var cycle = lifecycle; var token = lifetime.Token;
        busy = true; error = null; notice = null;
        try
        {
            var days = CalendarLayout.Days(targetAnchor, targetWeek);
            var result = await Api.ListRangeAsync(Utc(days[0]), Utc(days[^1].AddDays(1)), targetStatus, token);
            if (!Current(cycle)) return false;
            anchor = targetAnchor; week = targetWeek; status = targetStatus; rows = result; hasRange = true;
            day = days.Contains(targetDay.Date) ? targetDay.Date : targetAnchor.Date;
            viewed = null;
            if (discardEditor) { editing = conflict = false; selected = null; baseline = null; }
            return true;
        }
        catch (Exception) { if (Current(cycle)) error = T("RangeFailure"); return false; }
        finally { if (Current(cycle)) busy = false; }
    }
    async Task Reload() { if (await ConfirmLeaveAsync()) await LoadRange(anchor, week, status, day, true); }
    async Task Move(int delta)
    {
        if (!await ConfirmLeaveAsync()) return;
        var target = week ? anchor.AddDays(delta * 7) : anchor.AddMonths(delta);
        await LoadRange(target, week, status, week ? day.AddDays(delta * 7) : target.Date, true);
    }
    async Task Today() { if (await ConfirmLeaveAsync()) await LoadRange(TodayDate, week, status, TodayDate, true); }
    async Task ChangeView(ChangeEventArgs value)
    {
        filterRevision++;
        if (!await ConfirmLeaveAsync()) return;
        await LoadRange(day, value.Value?.ToString() == "week", status, day, true);
    }
    async Task ChangeStatus(ChangeEventArgs value)
    {
        filterRevision++;
        if (!await ConfirmLeaveAsync()) return;
        var target = value.Value?.ToString();
        if (Role != "Student" && target is not null && States.Contains(target)) await LoadRange(anchor, week, target, day, true);
    }
    async Task SelectDay(DateTime date)
    {
        if (!await ConfirmLeaveAsync()) return;
        day = date.Date; editing = conflict = false; selected = viewed = null; baseline = null;
    }
    async Task New()
    {
        if (!Active || Role == "Student" || !await ConfirmLeaveAsync()) return;
        selected = viewed = null; draftId = Guid.NewGuid(); title = details = location = "";
        start = day.AddHours(9); end = start.AddHours(1);
        editing = true; conflict = false; error = notice = null; baseline = Fields;
    }
    async Task Edit(EventResponse item)
    {
        if (!Active || !CanEdit(item) || !await ConfirmLeaveAsync()) return;
        BeginEdit(item);
    }
    void BeginEdit(EventResponse item)
    {
        selected = item; viewed = null; title = item.Title; details = item.Details ?? ""; location = item.Location ?? "";
        start = Local(item.Start); end = Local(item.End); editing = true; conflict = false; error = notice = null; baseline = Fields;
    }
    async Task CloseForm()
    {
        if (!await ConfirmLeaveAsync()) return;
        editing = conflict = false; viewed = selected; selected = null; baseline = null;
    }
    async Task Open(EventResponse item)
    {
        if (!await ConfirmLeaveAsync() || !Active) return;
        var cycle = lifecycle; busy = true; error = null;
        try
        {
            var latest = await Api.GetAsync(item.Id, lifetime.Token);
            if (Current(cycle)) { viewed = latest; editing = false; selected = null; baseline = null; }
        }
        catch { if (Current(cycle)) error = T("Error"); }
        finally { if (Current(cycle)) busy = false; }
    }
    void CloseDetail() { if (!Frozen) viewed = null; }
    async Task ReloadEdit()
    {
        if (selected is null || Frozen || !await ConfirmLeaveAsync()) return;
        var cycle = lifecycle; var id = selected.Id; busy = true;
        try
        {
            var latest = await Api.GetAsync(id, lifetime.Token);
            if (!Current(cycle)) return;
            if (CanEdit(latest)) BeginEdit(latest);
            else { viewed = latest; selected = null; editing = conflict = false; baseline = null; }
        }
        catch { if (Current(cycle)) error = T("Error"); }
        finally { if (Current(cycle)) busy = false; }
    }
    static bool Definite(Exception ex) => ex is IdentityApiException { StatusCode: { } code }
        && (int)code is >= 400 and < 500 && code != HttpStatusCode.RequestTimeout;
    void Failure(Exception ex)
    {
        if (!Active) return;
        conflict = selected is not null && pendingCreate is null && ex is IdentityApiException { StatusCode: HttpStatusCode.Conflict };
        error = T(ex is ArgumentException ? "InvalidLocalTime" : conflict ? "Conflict" : "Error");
    }
    async Task Save()
    {
        if (!Active || Role == "Student" || !editing || conflict || busy || pendingAction is not null) return;
        var cycle = lifecycle; var token = lifetime.Token; busy = true; error = null;
        var reconciling = pendingUpdate is not null;
        try
        {
            EventResponse result;
            if (selected is null)
            {
                var request = pendingCreate;
                if (request is null)
                {
                    var from = Utc(start); var to = Utc(end);
                    if (!ValidDuration(from, to)) return;
                    request = createRecovery.Begin(new(title, details, location, from, to, draftId));
                }
                result = await Api.CreateAsync(request, token);
                if (!Current(cycle)) return;
                createRecovery.Confirm();
            }
            else
            {
                var request = pendingUpdate;
                if (request is null)
                {
                    var from = Utc(start); var to = Utc(end);
                    if (!ValidDuration(from, to)) return;
                    request = new(selected.RowVersion, title, details, location, from, to);
                }
                if (reconciling)
                {
                    var latest = await Api.GetAsync(selected.Id, token);
                    if (!Current(cycle)) return;
                    if (Matches(latest, request)) { pendingUpdate = null; await Complete(latest); return; }
                    if (latest.RowVersion != request.RowVersion)
                    {
                        pendingUpdate = null; conflict = true; error = T("Conflict"); return;
                    }
                }
                pendingUpdate = request;
                result = await Api.UpdateAsync(selected.Id, request, token);
            }
            if (Current(cycle)) { pendingUpdate = null; await Complete(result); }
        }
        catch (Exception ex)
        {
            if (!Current(cycle)) return;
            if (selected is null) createRecovery.Fail(ex);
            else if (!reconciling && Definite(ex)) pendingUpdate = null;
            Failure(ex);
            // A read failure during reconciliation cannot disprove the earlier commit.
            if (pendingUpdate is not null) conflict = false;
        }
        finally { if (Current(cycle)) busy = false; }
    }
    bool ValidDuration(DateTimeOffset from, DateTimeOffset to)
    {
        if (to > from && to - from <= TimeSpan.FromDays(31)) return true;
        error = T("InvalidDuration"); return false;
    }
    static bool Matches(EventResponse item, UpdateEventRequest request) => item.RowVersion == request.RowVersion + 1
        && item.Title == request.Title.Trim() && item.Details == request.Details?.Trim() && item.Location == request.Location?.Trim()
        && item.Start == request.Start && item.End == request.End;
    async Task Complete(EventResponse result)
    {
        var cycle = lifecycle;
        editing = conflict = false; selected = null; baseline = null;
        await LoadRange(anchor, week, status, day);
        if (Current(cycle)) { viewed = result; notice = T("Saved"); }
    }
    async Task Change(EventResponse item, string operation)
    {
        if (!Active || !await ConfirmLeaveAsync()) return;
        if (operation is "approve" or "reject" ? Role != "InstitutionAdmin" || item.Status != "Pending" : operation != "cancel" || !CanEdit(item)) return;
        var cycle = lifecycle;
        if (!await JS.InvokeAsync<bool>("confirm", T(operation == "approve" ? "ConfirmApprove" : operation == "reject" ? "ConfirmReject" : "ConfirmCancel")) || !Current(cycle) || Frozen) return;
        pendingAction = new(item, operation);
        await SendAction(false);
    }
    async Task ConfirmAction() { if (!busy && pendingAction is not null && Active) await SendAction(true); }
    async Task SendAction(bool reconcile)
    {
        var action = pendingAction; if (action is null) return;
        var cycle = lifecycle; busy = true; error = null;
        try
        {
            if (reconcile)
            {
                var latest = await Api.GetAsync(action.Event.Id, lifetime.Token);
                if (!Current(cycle)) return;
                var expected = action.Operation == "approve" ? "Published" : action.Operation == "reject" ? "Rejected" : "Cancelled";
                if (latest.RowVersion == action.Event.RowVersion + 1 && latest.Status == expected)
                { pendingAction = null; await Complete(latest); return; }
                if (latest.RowVersion != action.Event.RowVersion)
                { pendingAction = null; viewed = latest; error = T("Conflict"); return; }
            }
            var result = await Api.ChangeAsync(action.Event.Id, action.Event.RowVersion, action.Operation, lifetime.Token);
            if (Current(cycle)) { pendingAction = null; await Complete(result); }
        }
        catch (Exception ex)
        {
            if (Current(cycle)) { if (!reconcile && Definite(ex)) pendingAction = null; error = T("Error"); }
        }
        finally { if (Current(cycle)) busy = false; }
    }
    public async Task<bool> ConfirmLeaveAsync()
    {
        if (Frozen) { error = T(busy ? "Busy" : "UncertainLeave"); return false; }
        var cycle = lifecycle;
        if (Dirty && !await JS.InvokeAsync<bool>("confirm", T("Discard"))) return false;
        return Current(cycle) && !Frozen;
    }
    async Task BeforeNavigation(LocationChangingContext context) { if (!await ConfirmLeaveAsync()) context.PreventNavigation(); }
    public void Dispose()
    {
        accountGuardRegistration?.Dispose(); Session.Changed -= SessionChanged;
        lifecycle++; lifetime.Cancel(); lifetime.Dispose();
    }
}
