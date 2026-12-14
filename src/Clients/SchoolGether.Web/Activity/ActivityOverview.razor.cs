using System.Globalization;
using Microsoft.AspNetCore.Components;
using SchoolGether.ApiClient.Calendar;
using SchoolGether.ApiClient.Coursework;
using SchoolGether.ApiClient.Identity;
using SchoolGether.Contracts.Calendar;
using SchoolGether.Contracts.Coursework;
using SchoolGether.Web.Calendar;
using SchoolGether.Web.Learning;

namespace SchoolGether.Web.Activity;

public sealed record ActivityTaskTarget(int TaskId, string AcademicYear);

public partial class ActivityOverview : IDisposable
{
    [Inject] private CourseworkApiClient Tasks { get; set; } = default!;
    [Inject] private CalendarApiClient Calendar { get; set; } = default!;
    [Inject] private IdentitySession Session { get; set; } = default!;
    [Inject] private TimeProvider Clock { get; set; } = default!;
    [Parameter] public EventCallback<ActivityTaskTarget> TaskRequested { get; set; }
    [Parameter] public EventCallback<string> TasksRequested { get; set; }
    [Parameter] public EventCallback<int> EventRequested { get; set; }
    [Parameter] public EventCallback CalendarRequested { get; set; }

    static readonly CultureInfo Pt = CultureInfo.GetCultureInfo("pt-PT");
    CancellationTokenSource lifetime = new();
    long generation, cycle;
    string identity = "", year = "";
    bool tasksBusy, eventsBusy, disposed;
    string? tasksError, eventsError;
    CourseworkActivityResponse? summary;
    IReadOnlyList<EventResponse>? events;
    DateTime eventsFrom, eventsTo;
    DateTimeOffset? eventsUpdated;
    bool Teacher => Session.Account?.Role == "Teacher";
    string Identity => $"{Session.Account?.Id}:{Session.Account?.InstitutionId}:{Session.Account?.Role}";
    bool Active => !disposed && generation == Session.Generation && identity == Identity && Session.Account?.Role is "Teacher" or "Student";
    bool Busy => tasksBusy || eventsBusy;
    bool Current(long requestCycle) => Active && requestCycle == cycle;
    DateTime Today => CalendarLayout.Local(Clock.GetUtcNow()).Date;
    static string T(string key) => ActivityMessages.Get(key);
    static string Format(string key, params object[] values) => string.Format(Pt, T(key), values);
    static string Date(DateTime value) => CalendarLayout.Local(new DateTimeOffset(DateTime.SpecifyKind(value, DateTimeKind.Utc))).ToString("ddd, d MMM · HH:mm", Pt);
    static string EventDate(EventResponse value) => $"{CalendarLayout.Local(value.Start).ToString("d MMM · HH:mm", Pt)} – {CalendarLayout.Local(value.End).ToString("d MMM · HH:mm", Pt)}";

    protected override async Task OnInitializedAsync()
    {
        generation = Session.Generation; identity = Identity;
        year = AcademicYearOptions.Current(DateOnly.FromDateTime(Today));
        Session.Changed += SessionChanged;
        await Refresh();
    }
    void SessionChanged()
    {
        if (generation == Session.Generation && identity == Identity) return;
        cycle++; lifetime.Cancel(); lifetime.Dispose(); lifetime = new();
        generation = Session.Generation; identity = Identity;
        summary = null; events = null; eventsUpdated = null;
        tasksError = eventsError = null; tasksBusy = eventsBusy = false;
        year = AcademicYearOptions.Current(DateOnly.FromDateTime(Today));
        _ = InvokeAsync(async () => { if (Active) await Refresh(); StateHasChanged(); });
    }
    async Task Refresh()
    {
        if (!Active || Busy) return;
        await Task.WhenAll(LoadTasks(), LoadEvents());
    }
    async Task ChangeYear(ChangeEventArgs args)
    {
        var target = args.Value?.ToString();
        if (!Active || Busy || target == year || target is null || !AcademicYearOptions.List(year, DateOnly.FromDateTime(Today)).Contains(target)) return;
        cycle++; year = target; summary = null; tasksError = null;
        await LoadTasks();
    }
    async Task LoadTasks()
    {
        if (!Active) return;
        var requestCycle = cycle; var requestedYear = year; var token = lifetime.Token;
        tasksBusy = true; tasksError = null;
        try
        {
            var result = await Tasks.ActivityAsync(requestedYear, token);
            if (Current(requestCycle) && year == requestedYear)
            {
                if (result.AcademicYear != requestedYear) throw new InvalidDataException("ActivityYearChanged");
                summary = result;
            }
        }
        catch (Exception) { if (Current(requestCycle)) tasksError = T("TasksFailure"); }
        finally { if (Current(requestCycle)) { tasksBusy = false; StateHasChanged(); } }
    }
    async Task LoadEvents()
    {
        if (!Active) return;
        var requestCycle = cycle; var token = lifetime.Token; var from = Today; var to = from.AddDays(7);
        eventsBusy = true; eventsError = null;
        try
        {
            // Only the first six published events are needed; Total proves whether the summary is limited.
            var result = await Calendar.ListAsync(CalendarLayout.Utc(from), CalendarLayout.Utc(to), "Published", ct: token);
            if (Current(requestCycle))
            {
                events = result.Items.OrderBy(x => x.Start).ThenBy(x => x.Id).Take(6).ToArray();
                eventsTotal = result.Total; eventsFrom = from; eventsTo = to;
                eventsUpdated = Clock.GetUtcNow();
            }
        }
        catch (Exception) { if (Current(requestCycle)) eventsError = T("EventsFailure"); }
        finally { if (Current(requestCycle)) { eventsBusy = false; StateHasChanged(); } }
    }
    int eventsTotal;
    Task OpenTask(CourseworkActivityItemResponse item, long renderedCycle) => Current(renderedCycle) ? TaskRequested.InvokeAsync(new ActivityTaskTarget(item.TaskId, year)) : Task.CompletedTask;
    Task OpenTasks(long renderedCycle) => Current(renderedCycle) ? TasksRequested.InvokeAsync(year) : Task.CompletedTask;
    Task OpenEvent(EventResponse item, long renderedCycle) => Current(renderedCycle) ? EventRequested.InvokeAsync(item.Id) : Task.CompletedTask;
    Task OpenCalendar(long renderedCycle) => Current(renderedCycle) ? CalendarRequested.InvokeAsync() : Task.CompletedTask;
    public void Dispose()
    {
        disposed = true; cycle++; Session.Changed -= SessionChanged;
        lifetime.Cancel(); lifetime.Dispose();
    }
}
