using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using SchoolGether.Application.Academic;
using SchoolGether.Application.Audit;
using SchoolGether.Application.Identity;
using SchoolGether.Domain.Coursework;

namespace SchoolGether.Application.Coursework;

public sealed record CourseworkInput(Guid ClientId, int CourseId, int ClassId, int UnitId, string AcademicYear, string Title, string Instructions, DateTime DueAtUtc);
public sealed class CourseworkScope
{
    internal CourseworkScope(int actorId, string actorName, int institutionId, string role, string operation, int? taskId) { ActorId = actorId; ActorName = actorName; InstitutionId = institutionId; Role = role; Operation = operation; TaskId = taskId; }
    public int ActorId { get; } public string ActorName { get; } public int InstitutionId { get; }
    public string Role { get; } public string Operation { get; } public int? TaskId { get; }
}
public sealed record CourseworkListFilter(string Search, string Status, DateTime NowUtc, int? ClassId = null, string Deadline = "any", DateTime WeekStartUtc = default, DateTime WeekEndUtc = default, IReadOnlyList<CourseworkActivityContext>? Rosters = null, string OrderBy = "newest");
public sealed record CourseworkFacet(int Id, string Name, int Count);
public sealed record CourseworkSummary(int DraftCount, int ActiveCount, int DueThisWeekCount, int PendingReviewCount, int PendingReviewTaskCount);
public sealed record CourseworkSearchMetadata(IReadOnlyList<LearningContext> Contexts, IReadOnlyList<CourseworkFacet> Subjects, IReadOnlyList<CourseworkFacet> Classes, IReadOnlyList<string> Years, CourseworkSummary Summary);
public sealed record CourseworkPage(IReadOnlyList<CourseworkTask> Items, int Total, CourseworkSearchMetadata Search, IReadOnlyDictionary<int, string>? StudentStatuses = null);
public interface ICourseworkStore
{
    Task<CourseworkPage> ListAsync(CourseworkScope scope, string year, int? unitId, IReadOnlyList<LearningContext> contexts, int page, int size, CancellationToken ct, CourseworkListFilter? filter = null);
    Task<CourseworkTask?> FindTaskAsync(CourseworkScope scope, int id, CancellationToken ct);
    Task<CourseworkTask?> FindByKeyAsync(CourseworkScope scope, Guid key, CancellationToken ct);
    Task<CourseworkSubmission?> FindSubmissionAsync(CourseworkScope scope, int taskId, int studentId, CancellationToken ct);
    Task<(IReadOnlyList<CourseworkSubmission> Items, int Total)> SubmissionsAsync(CourseworkScope scope, int taskId, IReadOnlyCollection<int> studentIds, int page, int size, CancellationToken ct);
    void Add(CourseworkScope scope, CourseworkTask task); void Add(CourseworkScope scope, CourseworkSubmission submission);
    void Bind(CourseworkScope scope, object entity);
    Task<T> ExecuteAsync<T>(CourseworkScope scope, Func<CancellationToken, Task<T>> action, CancellationToken ct);
}
public sealed record CourseworkStudentSubmission(CourseworkSubmission Submission, string StudentName);
public sealed partial class CourseworkService(ICurrentAccount current, IIdentityStore identities, ILearningContextDirectory contexts, ICourseworkContextDirectory students, ICourseworkStore store, IAuditWriter audit, TimeProvider clock, ICourseworkFileStore? files = null, SchoolGether.Application.Learning.ILearningFileStorage? storage = null, ICourseworkActivityStore? activityStore = null)
{
    async Task<CourseworkScope> Scope(string operation, int? id, CancellationToken ct)
    {
        var account = current.UserId is int uid ? await identities.FindForAuthenticationAsync(uid, ct) : null;
        if (account is null || account.Id != current.UserId || account.InstitutionId != current.InstitutionId || account.Role.ToString() != current.Role) throw new CourseworkException("InvalidSession");
        if (account.InstitutionId is not int tenant || current.Role is not ("Teacher" or "Student")) throw new CourseworkException("Forbidden");
        return new(account.Id, account.Name, tenant, current.Role!, operation, id);
    }
    static void Teacher(CourseworkScope s) { if (s.Role != "Teacher") throw new CourseworkException("Forbidden"); }
    static void Student(CourseworkScope s) { if (s.Role != "Student") throw new CourseworkException("Forbidden"); }
    static void Paging(int page, int size) { if (page < 1 || size is < 1 or > 100 || (long)(page - 1) * size > int.MaxValue) throw new CourseworkException("InvalidInput"); }
    static bool Contains(IEnumerable<LearningContext> rows, CourseworkTask t) => rows.Any(c => c.CourseId == t.CourseId && c.ClassId == t.ClassId && c.UnitId == t.UnitId);
    async Task<CourseworkTask> TaskFor(CourseworkScope s, int id, bool write, CancellationToken ct)
    {
        var task = await store.FindTaskAsync(s, id, ct) ?? throw new CourseworkException("NotFound");
        if (task.IsArchived || s.Role == "Teacher" && task.TeacherId != s.ActorId || s.Role == "Student" && !task.IsPublished) throw new CourseworkException("NotFound");
        if (write && s.Role == "Teacher" && !await contexts.LockForWriteAsync(task.CourseId, task.ClassId, task.UnitId, task.AcademicYear, ct)) throw new CourseworkException("NotFound");
        if (!Contains(await contexts.ListAsync(task.AcademicYear, ct), task)) throw new CourseworkException("NotFound");
        return task;
    }
    public async Task<CourseworkPage> ListAsync(string year, int? unitId, int page, int size, CancellationToken ct, int? classId = null, string? search = null, string? status = null, bool allYears = false, string? deadline = null, string? orderBy = null)
    {
        var s = await Scope("read", null, ct);
        Paging(page, size);
        if (unitId is <= 0 || classId is <= 0) throw new CourseworkException("InvalidInput");
        search = (search ?? "").Trim(); status = string.IsNullOrWhiteSpace(status) ? "all" : status.Trim();
        if (search.Length > 200 || !(s.Role == "Teacher" ? new[] { "all", "published", "draft" } : new[] { "all", "pending", "overdue", "submitted" }).Contains(status)) throw new CourseworkException("InvalidInput");
        deadline = string.IsNullOrWhiteSpace(deadline) ? "any" : deadline.Trim();
        if (!new[] { "any", "overdue", "thisWeek", "upcoming" }.Contains(deadline)) throw new CourseworkException("InvalidInput");
        orderBy = string.IsNullOrWhiteSpace(orderBy) ? "newest" : orderBy.Trim();
        if (orderBy is not ("newest" or "dueDate")) throw new CourseworkException("InvalidInput");
        var all = await contexts.ListAllAsync(ct);
        var authorizedContexts = allYears ? all : await contexts.ListAsync(year, ct);
        var now = clock.GetUtcNow().UtcDateTime;
        var zone = TimeZoneInfo.FindSystemTimeZoneById("Europe/Lisbon");
        var local = TimeZoneInfo.ConvertTimeFromUtc(now, zone);
        var monday = DateTime.SpecifyKind(local.Date.AddDays(-((int)local.DayOfWeek + 6) % 7), DateTimeKind.Unspecified);
        var start = TimeZoneInfo.ConvertTimeToUtc(monday, zone);
        var end = TimeZoneInfo.ConvertTimeToUtc(monday.AddDays(7), zone);
        IReadOnlyList<CourseworkActivityContext> rosters = [];
        if (s.Role == "Teacher" && authorizedContexts.Count != 0)
        {
            var eligible = await students.StudentIdsByClassAsync(authorizedContexts, ct);
            rosters = authorizedContexts.Select(context => new CourseworkActivityContext(context,
                eligible.GetValueOrDefault(context.ClassId) ?? [])).ToArray();
        }
        var result = await store.ListAsync(s, year, unitId, authorizedContexts, page, size, ct, new(search, status, now, classId, deadline, start, end, rosters, orderBy));
        return result with { Search = result.Search with { Years = all.Select(x => x.AcademicYear).Distinct().OrderDescending().ToArray() } };
    }
    public async Task<CourseworkTask> CreateAsync(CourseworkInput input, CancellationToken ct)
    {
        var s = await Scope("create", null, ct); Teacher(s);
        var hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(input))));
        var candidate = CourseworkTask.Create(s.InstitutionId, s.ActorId, input.ClientId, input.CourseId, input.ClassId, input.UnitId, input.AcademicYear, input.Title, input.Instructions, input.DueAtUtc, hash, clock.GetUtcNow().UtcDateTime);
        return await store.ExecuteAsync(s, async token => {
            if (!await contexts.LockForWriteAsync(input.CourseId, input.ClassId, input.UnitId, input.AcademicYear, token)) throw new CourseworkException("NotFound");
            if (!Contains(await contexts.ListAsync(input.AcademicYear, token), candidate)) throw new CourseworkException("NotFound");
            var existing = await store.FindByKeyAsync(s, input.ClientId, token); if (existing is not null) { if (existing.CreateHash != hash) throw new CourseworkException("VersionConflict"); return existing; }
            store.Add(s, candidate); Append(s, candidate.ClientId.ToString("D")); return candidate;
        }, ct);
    }
    public async Task<CourseworkTask> ChangeAsync(int id, long version, string operation, string? title, string? instructions, DateTime due, CancellationToken ct)
    {
        var s = await Scope(operation, id, ct); Teacher(s);
        return await store.ExecuteAsync(s, async token => { var task = await TaskFor(s, id, true, token); store.Bind(s, task);
            if (operation == "update") task.Update(version, title!, instructions!, due, clock.GetUtcNow().UtcDateTime);
            else if (operation == "publish") task.Publish(version, clock.GetUtcNow().UtcDateTime);
            else if (operation == "archive") task.Archive(version, clock.GetUtcNow().UtcDateTime);
            else throw new CourseworkException("InvalidInput"); Append(s, task.ClientId.ToString("D")); return task; }, ct);
    }
    public async Task<CourseworkSubmission?> SubmissionAsync(int id, CancellationToken ct)
    { var s = await Scope("read", id, ct); Student(s); var t = await TaskFor(s, id, false, ct); if (!await students.StudentHasContextAsync(t.CourseId, t.ClassId, t.UnitId, t.AcademicYear, s.ActorId, false, ct)) throw new CourseworkException("NotFound"); return await store.FindSubmissionAsync(s, id, s.ActorId, ct); }
    public async Task<CourseworkSubmission> SaveAsync(int id, long? version, string text, CancellationToken ct)
    {
        var s = await Scope("save", id, ct); Student(s);
        return await store.ExecuteAsync(s, async token => { var t = await TaskFor(s, id, false, token); if (!await students.StudentHasContextAsync(t.CourseId, t.ClassId, t.UnitId, t.AcademicYear, s.ActorId, true, token)) throw new CourseworkException("NotFound");
            var p = await store.FindSubmissionAsync(s, id, s.ActorId, token); if (p is null) { if (version is not null) throw new CourseworkException("VersionConflict"); p = CourseworkSubmission.Create(s.InstitutionId, id, s.ActorId, text, clock.GetUtcNow().UtcDateTime); store.Add(s, p); }
            else { if (version is null) throw new CourseworkException("VersionConflict"); store.Bind(s, p); p.Save(version.Value, text, clock.GetUtcNow().UtcDateTime); }
            Append(s, $"{id}:{s.ActorId}"); return p; }, ct);
    }
    public async Task<CourseworkSubmission> SubmitAsync(int id, long version, Guid key, CancellationToken ct)
    {
        var s = await Scope("submit", id, ct); Student(s);
        return await store.ExecuteAsync(s, async token => { var t = await TaskFor(s, id, false, token); if (!await students.StudentHasContextAsync(t.CourseId, t.ClassId, t.UnitId, t.AcademicYear, s.ActorId, true, token)) throw new CourseworkException("NotFound");
            var p = await store.FindSubmissionAsync(s, id, s.ActorId, token) ?? throw new CourseworkException("NotFound"); if (p.SubmittedAt is not null && p.SubmitClientId == key) return p;
            store.Bind(s, p); p.Submit(version, key, t.DueAtUtc, clock.GetUtcNow().UtcDateTime); Append(s, $"{id}:{s.ActorId}"); return p; }, ct);
    }
    public async Task<(IReadOnlyList<CourseworkStudentSubmission> Items, int Total)> SubmissionsAsync(int id, int page, int size, CancellationToken ct)
    {
        var s = await Scope("read", id, ct); Teacher(s); Paging(page, size); var t = await TaskFor(s, id, false, ct);
        var names = await students.StudentNamesAsync(t.CourseId, t.ClassId, t.UnitId, t.AcademicYear, ct);
        var result = await store.SubmissionsAsync(s, id, names.Keys.ToArray(), page, size, ct);
        return (result.Items.Select(p => new CourseworkStudentSubmission(p, names[p.StudentId])).ToArray(), result.Total);
    }
    public async Task<CourseworkSubmission> FeedbackAsync(int id, int student, long version, string text, CancellationToken ct)
    {
        var s = await Scope("feedback", id, ct); Teacher(s);
        return await store.ExecuteAsync(s, async token => { var t = await TaskFor(s, id, true, token); if (!await students.StudentHasContextAsync(t.CourseId, t.ClassId, t.UnitId, t.AcademicYear, student, true, token)) throw new CourseworkException("NotFound");
            var p = await store.FindSubmissionAsync(s, id, student, token) ?? throw new CourseworkException("NotFound"); store.Bind(s, p); p.SetFeedback(version, text, clock.GetUtcNow().UtcDateTime); Append(s, $"{id}:{student}"); return p; }, ct);
    }
    void Append(CourseworkScope s, string target) => audit.Append(new(new(s.ActorId, s.ActorName), "coursework." + s.Operation, "coursework:" + target, "success", "Confirmed", s.InstitutionId));
}
