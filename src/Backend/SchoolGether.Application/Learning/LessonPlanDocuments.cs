using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using SchoolGether.Domain.Calendar;
using SchoolGether.Domain.Learning;

namespace SchoolGether.Application.Learning;

public sealed record LessonPlanUpload(string Name, long Size, Func<Stream> Open);
public sealed partial class LessonPlanService
{
    public bool FilesEnabled => fileStorage?.Enabled == true;
    public async Task<LessonPlan> CreateWithDocumentsAsync(LessonPlanInput input, IReadOnlyList<LessonPlanUpload> files, CancellationToken ct)
    {
        var s = await Scope("create", null, ct);
        if (!FilesEnabled) throw new LearningMaterialException("FilesDisabled");
        if (files.Count is < 1 or > 5 || files.Any(x => x.Size is <= 0 or > 10 * 1024 * 1024) || files.Sum(x => x.Size) > 20 * 1024 * 1024) throw new LearningMaterialException("FileTooLarge");
        // Validate the draft and authorize its context before opening any upload streams.
        LessonPlan.Create(s.InstitutionId, s.ActorId, input.ClientId, input.CourseId, input.ClassId, input.UnitId, input.AcademicYear, input.Title, input.Date, input.Objectives, input.Content, input.Resources, "", clock.GetUtcNow().UtcDateTime, input.IsPublished);
        if (!HasContext(await contexts.ListAsync(input.AcademicYear, ct), input.CourseId, input.ClassId, input.UnitId)) throw new CalendarException("NotFound");
        var prepared = new List<PreparedLearningFile>(); LessonPlan? result = null;
        try
        {
            foreach (var file in files)
            {
                using var stream = file.Open();
                var saved = await fileStorage!.SaveAsync(file.Name, stream, ct); prepared.Add(saved);
                if (saved.Size != file.Size) throw new LearningMaterialException("InvalidFile");
            }
            var hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(new { Input = input, Documents = prepared.Select(x => new { x.Name, x.ContentType, x.Size, x.Hash }) }))));
            var candidate = LessonPlan.Create(s.InstitutionId, s.ActorId, input.ClientId, input.CourseId, input.ClassId, input.UnitId, input.AcademicYear, input.Title, input.Date, input.Objectives, input.Content, input.Resources, hash, clock.GetUtcNow().UtcDateTime, input.IsPublished);
            candidate.SetCreationDocuments(prepared.Select(x => new LessonPlanDocument(Guid.NewGuid(), x.Key, x.Name, x.ContentType, x.Size, x.Hash)).ToArray());
            try
            {
                result = await store.ExecuteAsync(s, async token =>
                {
                    await store.LockQuotaAsync(s, token);
                    if (!await contexts.LockForWriteAsync(input.CourseId, input.ClassId, input.UnitId, input.AcademicYear, token) || !HasContext(await contexts.ListAsync(input.AcademicYear, token), input.CourseId, input.ClassId, input.UnitId)) throw new CalendarException("NotFound");
                    var existing = await store.FindByKeyAsync(s, input.ClientId, token);
                    if (existing is not null) { if (existing.CreateHash != hash) throw new CalendarException("VersionConflict"); return existing; }
                    if (await store.UsageAsync(s, token) > 100 * 1024 * 1024 - prepared.Sum(x => x.Size)) throw new LearningMaterialException("FileQuotaExceeded");
                    store.Add(s, candidate); Append(s, candidate); return candidate;
                }, ct);
            }
            catch (CalendarException e) when (e.Code == "VersionConflict")
            {
                if (!HasContext(await contexts.ListAsync(input.AcademicYear, ct), input.CourseId, input.ClassId, input.UnitId)) throw new CalendarException("NotFound");
                result = await store.FindByKeyAsync(s, input.ClientId, ct);
                if (result is null || result.CreateHash != hash) { result = null; throw; }
            }
            return result;
        }
        finally
        {
            foreach (var file in prepared)
            {
                try { if (!store.WriteOutcomeUncertain && result?.Documents.Any(x => x.Key == file.Key) != true) await fileStorage!.DeleteAsync(file.Key, CancellationToken.None); }
                finally { fileStorage!.Release(file.Key); }
            }
        }
    }
    public async Task<(Stream Content, string Name, string ContentType)> DownloadDocumentAsync(int id, Guid documentId, CancellationToken ct)
    {
        var plan = await GetAsync(id, ct);
        var document = plan.Documents.SingleOrDefault(x => x.Id == documentId) ?? throw new CalendarException("NotFound");
        if (!FilesEnabled) throw new LearningMaterialException("FilesDisabled");
        return (await fileStorage!.OpenAsync(document.Key, ct), document.Name, document.ContentType);
    }
}
