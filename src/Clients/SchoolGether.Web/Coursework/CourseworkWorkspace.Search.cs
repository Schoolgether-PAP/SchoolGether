using System.Globalization;
using SchoolGether.Contracts.Coursework;
using SchoolGether.Contracts.Learning;
using SchoolGether.Web.Layout;
using SchoolGether.Web.Learning;

namespace SchoolGether.Web.Coursework;

public partial class CourseworkWorkspace
{
    string TaskView => Teacher ? status : status == "submitted" ? "completed" : status == "overdue" ? "overdue" : status == "pending" && deadlineFilter == "upcoming" ? "future" : "all";
    IReadOnlyList<WorkspaceFilterOption> TaskViews => Teacher
        ? [new("all",T("AllStates")), new("published",T("Published")), new("draft",T("Drafts"))]
        : [new("future",T("FutureTasks")), new("overdue",T("OverdueTasks")), new("completed",T("CompletedTasks")), new("all",T("AllStates"))];
    async Task SelectTaskView(string value)
    {
        if (!Active || SearchControlsDisabled) return;
        status = Teacher ? value : value switch { "future" => "pending", "overdue" => "overdue", "completed" => "submitted", _ => "all" };
        deadlineFilter = !Teacher && value == "future" ? "upcoming" : "any";
        await Load(1);
    }
    string ListState(CourseworkResponse task) => Teacher ? T(task.IsPublished ? "Published" : "Draft") : task.StudentStatus == "assessed" ? T("AssessedShort") : task.StudentStatus == "submitted" || appliedStatus == "submitted" ? T("SubmittedShort") : appliedStatus == "overdue" || task.DueAtUtc < DateTime.UtcNow && appliedStatus == "pending" ? T("OverdueTasks") : appliedStatus == "pending" ? T("PendingTasks") : T("ViewTaskState");
    bool allYears, appliedAllYears, listLoading;
    int? classFilterId;
    string deadlineFilter = "any", appliedDeadline = "any";
    long taskSearchRevision;
    CancellationTokenSource? taskSearchCancellation;
    CourseworkSearchMetadataResponse? searchMetadata;
    LearningContextResponse[] searchContexts = [];
    bool SearchControlsDisabled => Pending || busy && !listLoading;
    IReadOnlyList<WorkspaceFilterOption> TaskYearOptions => new[] { new WorkspaceFilterOption("*", T("SearchAllYears")) }
        .Concat((searchMetadata?.Years ?? AcademicYearOptions.List(year, DateOnly.FromDateTime(DateTime.Today)))
            .Append(year).Distinct().OrderDescending().Select(x => new WorkspaceFilterOption(x, x))).ToArray();
    IReadOnlyList<WorkspaceFilterOption> TaskClassOptions => new[] { new WorkspaceFilterOption("", T("AllClasses")) }
        .Concat(searchContexts.DistinctBy(x => x.ClassId).Select(x => new WorkspaceFilterOption(x.ClassId.ToString(CultureInfo.InvariantCulture), x.ClassName + (allYears ? " · " + x.AcademicYear : "")))).ToArray();
    IReadOnlyList<WorkspaceFilterOption> TaskSubjectOptions => new[] { new WorkspaceFilterOption("", T("AllSubjects")) }
        .Concat(searchContexts.DistinctBy(x => x.UnitId).Select(x => new WorkspaceFilterOption(x.UnitId.ToString(CultureInfo.InvariantCulture), x.UnitName))).ToArray();
    IReadOnlyList<WorkspaceFilterOption> TaskStatusOptions => new[] { new WorkspaceFilterOption("all", T("AllStates")) }
        .Concat(Teacher ? new[] { new WorkspaceFilterOption("published", T("Published")), new WorkspaceFilterOption("draft", T("Draft")) }
            : new[] { new WorkspaceFilterOption("pending", T("PendingTasks")), new WorkspaceFilterOption("overdue", T("OverdueTasks")), new WorkspaceFilterOption("submitted", T("SubmittedTasks")) }).ToArray();
    IReadOnlyList<WorkspaceFilterOption> TaskDeadlineOptions => [new("any",T("AnyDeadline")),new("thisWeek",T("ThisWeek")),new("upcoming",T("Upcoming")),new("overdue",T("DeadlinePassed"))];
    IReadOnlyList<WorkspaceSearchChip> TaskFilterChips
    {
        get
        {
            var chips = new List<WorkspaceSearchChip>();
            if (!allYears) chips.Add(new("year", T("Year") + ": " + year));
            if (classFilterId is int c) chips.Add(new("class", T("Class") + ": " + (searchContexts.FirstOrDefault(x=>x.ClassId==c)?.ClassName ?? c.ToString(CultureInfo.InvariantCulture))));
            if (unitId is int u) chips.Add(new("unit", T("Subject") + ": " + (searchContexts.FirstOrDefault(x=>x.UnitId==u)?.UnitName ?? u.ToString(CultureInfo.InvariantCulture))));
            if (status!="all" && TaskView=="all") chips.Add(new("status",T("Status") + ": " + TaskStatusOptions.FirstOrDefault(x=>x.Value==status)?.Label));
            if (deadlineFilter!="any" && TaskView!="future") chips.Add(new("deadline",T("Due") + ": " + TaskDeadlineOptions.FirstOrDefault(x=>x.Value==deadlineFilter)?.Label));
            return chips;
        }
    }
    IReadOnlyList<WorkspaceSearchSuggestion> TaskSuggestions
    {
        get
        {
            if (string.IsNullOrWhiteSpace(appliedSearch) || search.Trim()!=appliedSearch || listLoading) return [];
            var prefix = $"{generation}:{taskSearchRevision}:";
            var result = rows.Take(5).Select(t => new WorkspaceSearchSuggestion(prefix+"task:"+t.Id,t.Title,Label(t)+" · "+t.AcademicYear,T(t.IsPublished?"Published":"Draft"))).ToList();
            if (searchMetadata is { } metadata)
            {
                result.AddRange(metadata.Subjects.Where(x=>x.Count>0 && x.Name.Contains(appliedSearch,StringComparison.OrdinalIgnoreCase)).Take(3)
                    .Select(x=>new WorkspaceSearchSuggestion(prefix+"unit:"+x.Id,T("Subject")+" "+x.Name,string.Format(T("TaskCount"),x.Count))));
                result.AddRange(metadata.Classes.Where(x=>x.Count>0 && x.Name.Contains(appliedSearch,StringComparison.OrdinalIgnoreCase)).Take(3)
                    .Select(x=>new WorkspaceSearchSuggestion(prefix+"class:"+x.Id,T("Class")+" "+x.Name,string.Format(T("TaskCount"),x.Count))));
            }
            return result;
        }
    }

    async Task SearchTyped(string query)
    {
        if (!Active || editing || detail is not null || SearchControlsDisabled) return;
        search=query; await Load(1);
    }
    async Task SelectTaskFilter(string key, string value)
    {
        if (!Active || SearchControlsDisabled) return;
        switch(key)
        {
            case "year": allYears=value=="*"; if(!allYears)year=value; classFilterId=null; unitId=null; break;
            case "class": classFilterId=int.TryParse(value,out var c)?c:null; break;
            case "unit": unitId=int.TryParse(value,out var u)?u:null; break;
            case "status": status=value; break;
            case "deadline": deadlineFilter=value; break;
        }
        await Load(1);
    }
    async Task RemoveTaskFilter(string key)
    {
        if (!Active || SearchControlsDisabled) return;
        switch(key)
        {
            case "year": allYears=true; break;
            case "class": classFilterId=null; break;
            case "unit": unitId=null; break;
            case "status": status="all"; break;
            case "deadline": deadlineFilter="any"; break;
        }
        await Load(1);
    }
    async Task ClearTaskFilters()
    {
        if (!Active || SearchControlsDisabled) return;
        classFilterId=unitId=null;status="all";deadlineFilter="any";allYears=true;await Load(1);
    }
    async Task SearchAllYears() { if (!Active || SearchControlsDisabled) return; allYears=true;await Load(1); }
    void CreateFromTaskSearch()
    {
        if (!Active || !Teacher || SearchControlsDisabled || contexts.Length==0) return;
        var proposed=search.Trim(); New();if(editing)title=proposed.Length>200?proposed[..200]:proposed;
    }
    async Task ChooseTaskSuggestion(WorkspaceSearchSuggestion item)
    {
        if (!Active || SearchControlsDisabled) return;
        var parts=item.Key.Split(':');
        if(parts.Length!=4 || !long.TryParse(parts[0],out var g) || !long.TryParse(parts[1],out var revision) || g!=generation || revision!=taskSearchRevision || !int.TryParse(parts[3],out var id)) return;
        if(parts[2]=="task")
        {
            CourseworkResponse? target=null;
            await Action(async()=>{ var latest=await Api.GetAsync(id,lifetime.Token);if(Active && g==generation && revision==taskSearchRevision)target=latest;});
            if(target is not null && Active && g==generation && revision==taskSearchRevision)await Open(target);
        }
        else if(parts[2] is "unit" or "class") { search="";await SelectTaskFilter(parts[2],id.ToString(CultureInfo.InvariantCulture)); }
    }
    void CancelTaskSearch() { taskSearchRevision++;taskSearchCancellation?.Cancel();taskSearchCancellation?.Dispose();taskSearchCancellation=null;listLoading=false;searchMetadata=null;searchContexts=[]; }
}
