using Microsoft.EntityFrameworkCore;
using SchoolGether.Application.Coursework;
using SchoolGether.Infrastructure.Persistence;

namespace SchoolGether.Infrastructure.Coursework;
internal sealed class CourseworkFileUsageDirectory(SchoolGetherDbContext db) : ICourseworkFileUsageDirectory
{
    public async Task<long> UsageAsync(int institutionId, CancellationToken ct)
    {
        if (db.Database.CurrentTransaction is null || db.Database.ProviderName == "Microsoft.EntityFrameworkCore.Sqlite")
            return await db.CourseworkTasks.IgnoreQueryFilters().Where(x => x.InstitutionId == institutionId).SumAsync(x => x.FileSize ?? 0, ct) + await db.CourseworkSubmissions.IgnoreQueryFilters().Where(x => x.InstitutionId == institutionId).SumAsync(x => x.FileSize ?? 0, ct);
        var tasks = await db.Database.SqlQuery<long>($"SELECT COALESCE(file_size,0) AS Value FROM coursework_task WHERE institution_id={institutionId} FOR UPDATE").ToArrayAsync(ct);
        var answers = await db.Database.SqlQuery<long>($"SELECT COALESCE(file_size,0) AS Value FROM coursework_submission WHERE institution_id={institutionId} FOR UPDATE").ToArrayAsync(ct);
        return tasks.Sum() + answers.Sum();
    }
    public async Task<bool> IsReferencedAsync(string key, CancellationToken ct) => await db.CourseworkTasks.IgnoreQueryFilters().AnyAsync(x => x.FileKey == key, ct) || await db.CourseworkSubmissions.IgnoreQueryFilters().AnyAsync(x => x.FileKey == key, ct);
}
