using Microsoft.EntityFrameworkCore;
using SchoolGether.Infrastructure.Persistence;

namespace SchoolGether.Infrastructure.Learning;

// Operação de manutenção local. Executar com a API parada ou num único processo;
// nunca eliminar por idade sem confirmar a ausência de referência SQL.
public sealed class LearningFileCleanup(SchoolGetherDbContext db, LearningFileStorage storage, TimeProvider clock, SchoolGether.Application.Coursework.ICourseworkFileUsageDirectory coursework, SchoolGether.Application.Conversations.IConversationFileUsageDirectory conversations)
{
    public async Task<int> RunOnceAsync(CancellationToken ct)
    {
        var removed = 0;
        foreach (var key in storage.OrphanCandidates(clock.GetUtcNow().UtcDateTime.AddHours(-24)))
        {
            ct.ThrowIfCancellationRequested();
            if (await db.LearningMaterials.IgnoreQueryFilters().AnyAsync(x => x.FileKey == key, ct)) continue;
            if (await db.LessonPlans.IgnoreQueryFilters().AnyAsync(x => x.DocumentsJson != null && x.DocumentsJson.Contains(key), ct)) continue;
            if (await coursework.IsReferencedAsync(key, ct)) continue;
            if (await conversations.IsReferencedAsync(key, ct)) continue;
            if (storage.IsActive(key)) continue;
            await storage.DeleteAsync(key, ct); removed++;
        }
        return removed;
    }
}
