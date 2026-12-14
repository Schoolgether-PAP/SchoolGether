using SchoolGether.Domain.Learning;

namespace SchoolGether.Application.Learning;

public interface ILearningMaterialFileStore
{
    bool WriteOutcomeUncertain { get; }
    Task<LearningMaterial?> FindReadableAsync(LearningMaterialScope scope, int id, CancellationToken ct);
    Task LockQuotaAsync(LearningMaterialScope scope, CancellationToken ct);
    Task<long> UsageAsync(LearningMaterialScope scope, CancellationToken ct);
}

public sealed partial class LearningMaterialService
{
    const long InstitutionLimit = 100 * 1024 * 1024;
    public bool FilesEnabled => fileStorage?.Enabled == true;

    public async Task<LearningMaterial> AttachAsync(int id, long version, Guid clientId, string name, Stream content, CancellationToken ct)
    {
        var s = await Scope("attach", id, ct);
        if (fileStore is null || fileStorage?.Enabled != true) throw new LearningMaterialException("FilesDisabled");
        // Authorize before accepting bytes or touching the private storage directory.
        var material = await store.FindAsync(s, id, ct) ?? throw new LearningMaterialException("NotFound");
        await RequireContext(material, ct);
        if (material.IsArchived) throw new LearningMaterialException("StateConflict");
        if (clientId == Guid.Empty) throw new LearningMaterialException("InvalidFile");
        if (material.FileKey is not null && material.FileClientId != clientId) throw new LearningMaterialException("FileAlreadyAttached");
        if (material.FileKey is null && material.RowVersion != version) throw new LearningMaterialException("VersionConflict");
        var prepared = await fileStorage.SaveAsync(name, content, ct);
        var persisted = false;
        try
        {
            var result = await store.ExecuteAsync(s, async token =>
            {
                // All pedagogical file uploads reserve the tenant before taking entity locks.
                await fileStore.LockQuotaAsync(s, token);
                if (!await contexts.LockForWriteAsync(material.CourseId, material.ClassId, material.UnitId, material.AcademicYear, token)) throw new LearningMaterialException("NotFound");
                await RequireContext(material, token);
                // The row may have changed while awaiting the tenant lock; the store refreshes it.
                var p = await store.FindAsync(s, id, token) ?? throw new LearningMaterialException("NotFound");
                if (p.IsArchived) throw new LearningMaterialException("StateConflict");
                if (p.FileKey is not null)
                {
                    if (p.FileClientId == clientId && p.FileHash == prepared.Hash && p.FileName == prepared.Name && p.FileSize == prepared.Size) return p;
                    throw new LearningMaterialException("FileAlreadyAttached");
                }
                if (await fileStore.UsageAsync(s, token) > InstitutionLimit - prepared.Size) throw new LearningMaterialException("FileQuotaExceeded");
                store.Bind(s, p);
                p.Attach(version, clientId, prepared.Key, prepared.Name, prepared.ContentType, prepared.Size, prepared.Hash, clock.GetUtcNow().UtcDateTime);
                // Preserve the file if the outcome of COMMIT becomes uncertain; never delete a referenced attachment.
                Append(s, p);
                return p;
            }, ct);
            persisted = result.FileKey == prepared.Key;
            return result;
        }
        finally
        {
            try { if (!persisted && !fileStore.WriteOutcomeUncertain) await fileStorage.DeleteAsync(prepared.Key, CancellationToken.None); }
            finally { fileStorage.Release(prepared.Key); }
        }
    }

    public async Task<(Stream Content, string Name, string ContentType)> DownloadAsync(int id, CancellationToken ct)
    {
        var s = await Scope("read", id, ct);
        if (fileStore is null || fileStorage?.Enabled != true) throw new LearningMaterialException("FilesDisabled");
        var p = await fileStore.FindReadableAsync(s, id, ct) ?? throw new LearningMaterialException("NotFound");
        if (p.IsArchived || p.FileKey is null || s.Role == "Student" && !p.IsPublished) throw new LearningMaterialException("NotFound");
        await RequireContext(p, ct);
        return (await fileStorage.OpenAsync(p.FileKey, ct), p.FileName!, p.FileContentType!);
    }

    async Task RequireContext(LearningMaterial p, CancellationToken ct)
    {
        if (!HasContext(await contexts.ListAsync(p.AcademicYear, ct), p.CourseId, p.ClassId, p.UnitId)) throw new LearningMaterialException("NotFound");
    }
}
