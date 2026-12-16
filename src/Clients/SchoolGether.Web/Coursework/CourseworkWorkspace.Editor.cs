using System.Globalization;
using System.Net;
using System.Text.Json;
using Microsoft.JSInterop;
using SchoolGether.ApiClient.Identity;
using SchoolGether.Contracts.Coursework;
using SchoolGether.Contracts.Learning;

namespace SchoolGether.Web.Coursework;

public partial class CourseworkWorkspace
{
    LearningContextResponse[] editorContexts = [];
    string editorClassId = "";
    LearningContextResponse[] EditorClasses => editorContexts.DistinctBy(x => x.ClassId).OrderBy(x => x.ClassName, StringComparer.Create(CultureInfo.GetCultureInfo("pt-PT"), true)).ThenBy(x => x.AcademicYear).ToArray();
    LearningContextResponse[] EditorSubjects => editorContexts.Where(x => x.ClassId.ToString(CultureInfo.InvariantCulture) == editorClassId).OrderBy(x => x.UnitName, StringComparer.Create(CultureInfo.GetCultureInfo("pt-PT"), true)).ToArray();
    string EditorContextLabel { get { var context = editorContexts.FirstOrDefault(x => Key(x) == contextKey); return context is null ? T("Choose") : $"{context.ClassName} · {context.UnitName}"; } }
    string EditorSubjectMark { get { var name = editorContexts.FirstOrDefault(x => Key(x) == contextKey)?.UnitName; return string.IsNullOrWhiteSpace(name) ? "SG" : new string(name.Where(char.IsLetter).Take(3).ToArray()).ToUpperInvariant(); } }
    void ChangeEditorClass(string value)
    {
        if (busy || Pending || selected is not null) return;
        editorClassId = EditorClasses.Any(x => x.ClassId.ToString(CultureInfo.InvariantCulture) == value) ? value : "";
        contextKey = "";
    }
    void ChangeEditorSubject(string value)
    {
        if (busy || Pending || selected is not null) return;
        contextKey = EditorSubjects.Any(x => Key(x) == value) ? value : "";
    }
    async Task New()
    {
        if (!Active || !Teacher || busy || Pending) return;
        selected = null; editorContexts = []; editorClassId = contextKey = "";
        title = instructions = dueLocal = ""; editorConflict = false; editorRevision++; editorBaseline = ""; editing = true;
        await LoadEditorContexts();
    }
    async Task RestoreEditorContext()
    {
        if (pending is not { } request || !Active) return;
        var g = generation;
        try
        {
            var available = await ContextsApi.ListAsync(request.AcademicYear, lifetime.Token, allYears: true);
            if (!Active || g != generation) return;
            editorContexts = available;
            editorClassId = request.ClassId.ToString(CultureInfo.InvariantCulture);
        }
        catch (OperationCanceledException) when (lifetime.IsCancellationRequested) { }
        catch { if (Active && g == generation) error = T("EditorContextsFailure"); }
    }
    async Task LoadEditorContexts()
    {
        if (!Active || !Teacher || busy || Pending || selected is not null) return;
        var g = generation; busy = true; error = null;
        try
        {
            var available = await ContextsApi.ListAsync(year, lifetime.Token, allYears: true);
            if (!Active || g != generation) return;
            editorContexts = available;
            var preferredClass = classFilterId ?? PreferredClass?.ClassId;
            editorClassId = available.Any(x => x.ClassId == preferredClass) ? preferredClass!.Value.ToString(CultureInfo.InvariantCulture) : "";
            var preferred = available.FirstOrDefault(x => x.ClassId == preferredClass && x.UnitId == unitId);
            if (preferred is null && PreferredClass is not null && available.Count(x => x.ClassId == preferredClass) == 1)
                preferred = available.First(x => x.ClassId == preferredClass);
            contextKey = preferred is null ? "" : Key(preferred);
        }
        catch (OperationCanceledException) when (lifetime.IsCancellationRequested) { }
        catch { if (Active && g == generation) error = T("EditorContextsFailure"); }
        finally { if (Active && g == generation) busy = false; }
    }
    string EditorDueLabel => DateTime.TryParse(dueLocal, CultureInfo.InvariantCulture, DateTimeStyles.None, out var value) ? value.ToString("g") : dueLocal;
    string editorBaseline = "";
    bool editorPublishUncertain, editorConflict;
    int editorRevision;
    string EditorFields => JsonSerializer.Serialize(new[] { contextKey, title, instructions, dueLocal });
    bool EditorDetailsDirty => editorConflict || selected is null || EditorFields != editorBaseline;
    bool CanPublishEditor => Active && editing && selected is { IsPublished: false } && !busy &&
        !EditorDetailsDirty && fileActivity.Count == 0 && assessmentDirty.Count == 0 && pending is null;

    async Task SaveTask()
    {
        if (!Active || busy || editorConflict || fileActivity.Count != 0 || assessmentDirty.Count != 0 || editorPublishUncertain) return;
        var context = editorContexts.FirstOrDefault(x => Key(x) == contextKey && x.ClassId.ToString(CultureInfo.InvariantCulture) == editorClassId);
        if (context is null && pending is null) { error = T("EditorContextRequired"); return; }
        var g = generation;
        var utc = await JS.InvokeAsync<string?>("courseworkTime.toUtc", dueLocal);
        if (!Active || g != generation) return;
        if (utc is null || !DateTime.TryParse(utc, null, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out var due))
        { error = T("InvalidTime"); return; }
        busy = true; error = null;
        try
        {
            CourseworkResponse saved;
            if (selected is null)
            {
                var request = pending ?? Creation.Begin(new(Guid.NewGuid(), context!.CourseId, context.ClassId, context.UnitId, context.AcademicYear, title, instructions, due));
                saved = await Api.CreateAsync(request, lifetime.Token);
                if (!Active || g != generation) return;
                Creation.Complete(request);
            }
            else saved = await Api.UpdateAsync(selected.Id, new(selected.RowVersion, title, instructions, due), lifetime.Token);
            if (!Active || g != generation) return;
            selected = saved;
            title = saved.Title; instructions = saved.Instructions;
            dueLocal = await JS.InvokeAsync<string>("courseworkTime.toLocal", saved.DueAtUtc);
            if (!Active || g != generation) return;
            editorBaseline = EditorFields;
            // Keep the confirmed draft open so files and assessment can be configured before publication.
            await Load();
        }
        catch (IdentityApiException ex)
        {
            if (Active && g == generation)
            { Creation.Fail((int)ex.StatusCode.GetValueOrDefault()); if (selected is not null && ex.StatusCode == HttpStatusCode.Conflict) editorConflict = true; error = T(editorConflict ? "EditorConflict" : ex.StatusCode == HttpStatusCode.Conflict ? "Conflict" : "Failure"); }
        }
        catch
        {
            if (Active && g == generation) { Creation.MarkUncertain(); error = T("Failure"); }
        }
        finally { if (Active && g == generation) busy = false; }
    }

    void EditorUpdated(CourseworkResponse value)
    {
        if (!Active || !editing || selected?.Id != value.Id) return;
        if (!SameEditorDetails(selected, value))
        {
            editorConflict = true; error = T("EditorConflict"); return;
        }
        selected = value;
        rows = rows.Select(x => x.Id == value.Id ? value : x).ToArray();
    }

    static bool SameEditorDetails(CourseworkResponse left, CourseworkResponse right) =>
        left.Id == right.Id && left.CourseId == right.CourseId && left.ClassId == right.ClassId &&
        left.UnitId == right.UnitId && left.AcademicYear == right.AcademicYear && left.Title == right.Title &&
        left.Instructions == right.Instructions && left.DueAtUtc == right.DueAtUtc;

    async Task ReloadEditor()
    {
        if (!Active || busy || Pending || selected is null) return;
        var g = generation; var id = selected.Id;
        if (!await ConfirmDiscard() || !Active || g != generation) return;
        busy = true;
        try
        {
            var latest = await Api.GetAsync(id, lifetime.Token);
            if (!Active || g != generation || !editing || selected?.Id != id) return;
            var localDue = await JS.InvokeAsync<string>("courseworkTime.toLocal", latest.DueAtUtc);
            if (!Active || g != generation) return;
            selected = latest; title = latest.Title; instructions = latest.Instructions; dueLocal = localDue;
            editorConflict = false; assessmentDirty.Clear(); editorRevision++;
            editorBaseline = EditorFields; error = null;
            rows = rows.Select(x => x.Id == id ? latest : x).ToArray();
        }
        catch { if (Active && g == generation) error = T("Failure"); }
        finally { if (Active && g == generation) busy = false; }
    }

    async Task RefreshEditorFile()
    {
        if (!Active || !editing || selected is null) return;
        var g = generation; var id = selected.Id;
        var latest = await Api.GetAsync(id, lifetime.Token);
        if (Active && g == generation && editing && selected?.Id == id) EditorUpdated(latest);
    }

    async Task PublishEditor()
    {
        if (!CanPublishEditor) return;
        var original = selected!; var g = generation;
        var previouslyUncertain = editorPublishUncertain;
        busy = true; error = null;
        try
        {
            // A retry first reads the task, avoiding a second publication after a lost response.
            var latest = await Api.GetAsync(original.Id, lifetime.Token);
            if (!Active || g != generation) return;
            if (latest.IsPublished)
            {
                editorPublishUncertain = false;
                EditorUpdated(latest);
                if (latest.Title != original.Title || latest.Instructions != original.Instructions || latest.DueAtUtc != original.DueAtUtc) error = T("Conflict");
                return;
            }
            if (latest.RowVersion != original.RowVersion)
            { editorPublishUncertain = false; editorConflict = true; error = T("EditorConflict"); return; }
            editorPublishUncertain = true;
            var published = await Api.PublishAsync(original.Id, original.RowVersion, lifetime.Token);
            if (Active && g == generation) { editorPublishUncertain = false; EditorUpdated(published); }
        }
        catch (IdentityApiException ex)
        {
            if (Active && g == generation)
            {
                if (!previouslyUncertain && (int)ex.StatusCode.GetValueOrDefault() is >= 400 and < 500 && ex.StatusCode is not (HttpStatusCode.TooManyRequests or HttpStatusCode.RequestTimeout))
                    editorPublishUncertain = false;
                error = T(editorPublishUncertain ? "EditorPublishPending" : ex.StatusCode == HttpStatusCode.Conflict ? "Conflict" : "Failure");
            }
        }
        catch { if (Active && g == generation) error = T(editorPublishUncertain ? "EditorPublishPending" : "Failure"); }
        finally { if (Active && g == generation) busy = false; }
    }
}
