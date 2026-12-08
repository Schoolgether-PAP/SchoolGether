using SchoolGether.Domain.Coursework;

namespace SchoolGether.Application.Coursework;
public interface ICourseworkFileUsageDirectory
{
    Task<long> UsageAsync(int institutionId, CancellationToken ct);
    Task<bool> IsReferencedAsync(string key, CancellationToken ct);
}
public interface ICourseworkFileStore
{
    bool WriteOutcomeUncertain { get; }
    Task LockQuotaAsync(CourseworkScope scope, CancellationToken ct);
    Task<long> UsageAsync(CourseworkScope scope, CancellationToken ct);
}
public sealed partial class CourseworkService
{
    public bool FilesEnabled => storage?.Enabled == true;
    public async Task<object> AttachAsync(int id, bool submission, long version, Guid clientId, string name, Stream content, CancellationToken ct)
    {
        var s = await Scope(submission ? "submission-file" : "task-file", id, ct);
        if (submission) Student(s); else Teacher(s);
        if (files is null || storage?.Enabled != true) throw new CourseworkException("FilesDisabled");
        var before = await TaskFor(s, id, false, ct);
        if (submission)
        {
            if (!await students.StudentHasContextAsync(before.CourseId, before.ClassId, before.UnitId, before.AcademicYear, s.ActorId, false, ct)) throw new CourseworkException("NotFound");
            var answer = await store.FindSubmissionAsync(s, id, s.ActorId, ct) ?? throw new CourseworkException("NotFound");
            if (answer.SubmittedAt is not null) throw new CourseworkException("StateConflict");
        }
        else if (before.IsPublished) throw new CourseworkException("StateConflict");
        if (clientId == Guid.Empty) throw new CourseworkException("InvalidInput");
        var prepared = await storage.SaveAsync(name, content, ct);
        var persisted = false; string? previous = null;
        try
        {
            var result = await store.ExecuteAsync(s, async token =>
            {
                await files.LockQuotaAsync(s, token);
                var task = await TaskFor(s, id, !submission, token);
                object target;
                if (submission)
                {
                    if (!await students.StudentHasContextAsync(task.CourseId, task.ClassId, task.UnitId, task.AcademicYear, s.ActorId, true, token)) throw new CourseworkException("NotFound");
                    var answer = await store.FindSubmissionAsync(s, id, s.ActorId, token) ?? throw new CourseworkException("NotFound");
                    if (answer.SubmittedAt is not null) throw new CourseworkException("StateConflict");
                    target = answer;
                }
                else { if (task.IsPublished) throw new CourseworkException("StateConflict"); target = task; }
                var owner = (ICourseworkFile)target;
                if (owner.FileClientId == clientId)
                {
                    if (owner.FileHash == prepared.Hash && owner.FileName == prepared.Name && owner.FileSize == prepared.Size) return target;
                    throw new CourseworkException("VersionConflict");
                }
                if (await files.UsageAsync(s, token) - (owner.FileSize ?? 0) > 100L * 1024 * 1024 - prepared.Size) throw new CourseworkException("FileQuotaExceeded");
                store.Bind(s, target); previous = owner.FileKey;
                if (target is CourseworkTask t) t.Attach(version, clientId, prepared.Key, prepared.Name, prepared.ContentType, prepared.Size, prepared.Hash, clock.GetUtcNow().UtcDateTime);
                else ((CourseworkSubmission)target).Attach(version, clientId, prepared.Key, prepared.Name, prepared.ContentType, prepared.Size, prepared.Hash, clock.GetUtcNow().UtcDateTime);
                Append(s, target is CourseworkTask c ? c.ClientId.ToString("D") : $"{id}:{s.ActorId}"); return target;
            }, ct);
            persisted = ((ICourseworkFile)result).FileKey == prepared.Key;
            if (persisted && previous is not null)
            {
                try { await storage.DeleteAsync(previous, CancellationToken.None); }
                catch (Exception e) when (e is IOException or UnauthorizedAccessException or SchoolGether.Domain.Learning.LearningMaterialException) { /* Reconciliação offline conserva o resultado confirmado. */ }
            }
            return result;
        }
        finally
        {
            try { if (!persisted && !files.WriteOutcomeUncertain) await storage.DeleteAsync(prepared.Key, CancellationToken.None); }
            finally { storage.Release(prepared.Key); }
        }
    }

    public async Task<(Stream Content, string Name, string ContentType)> DownloadFileAsync(int id, int? studentId, bool ownSubmission, CancellationToken ct)
    {
        var s = await Scope("read", id, ct);
        if (files is null || storage?.Enabled != true) throw new CourseworkException("FilesDisabled");
        var task = await TaskFor(s, id, false, ct); ICourseworkFile owner = task;
        if (ownSubmission || studentId is not null)
        {
            var student = ownSubmission ? s.ActorId : studentId!.Value;
            if (s.Role == "Student" && student != s.ActorId) throw new CourseworkException("NotFound");
            if (!await students.StudentHasContextAsync(task.CourseId, task.ClassId, task.UnitId, task.AcademicYear, student, false, ct)) throw new CourseworkException("NotFound");
            var answer = await store.FindSubmissionAsync(s, id, student, ct) ?? throw new CourseworkException("NotFound");
            if (s.Role == "Teacher" && answer.SubmittedAt is null) throw new CourseworkException("NotFound");
            owner = answer;
        }
        if (owner.FileKey is null) throw new CourseworkException("NotFound");
        return (await storage.OpenAsync(owner.FileKey, ct), owner.FileName!, owner.FileContentType!);
    }
}
