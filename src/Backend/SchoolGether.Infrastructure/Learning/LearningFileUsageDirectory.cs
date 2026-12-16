using Microsoft.EntityFrameworkCore;
using SchoolGether.Application.Learning;
using SchoolGether.Infrastructure.Persistence;

namespace SchoolGether.Infrastructure.Learning;
internal sealed class LearningFileUsageDirectory(SchoolGetherDbContext db) : ILearningFileUsageDirectory
{
    public async Task<long> UsageAsync(int institutionId, CancellationToken ct)
    {
        var documents = await db.LessonPlans.IgnoreQueryFilters().Where(x => x.InstitutionId == institutionId && x.DocumentsJson != null).Select(x => x.DocumentsJson).ToArrayAsync(ct);
        var plans = documents.Sum(x => System.Text.Json.JsonSerializer.Deserialize<SchoolGether.Domain.Learning.LessonPlanDocument[]>(x!)!.Sum(d => d.Size));
        if (db.Database.CurrentTransaction is null || db.Database.ProviderName == "Microsoft.EntityFrameworkCore.Sqlite") return plans + await db.LearningMaterials.IgnoreQueryFilters().Where(x => x.InstitutionId == institutionId).SumAsync(x => x.FileSize ?? 0, ct);
        return plans + (await db.Database.SqlQuery<long>($"SELECT COALESCE(file_size,0) AS Value FROM learning_material WHERE institution_id={institutionId} FOR UPDATE").ToArrayAsync(ct)).Sum();
    }
}
