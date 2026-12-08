using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using Microsoft.Extensions.DependencyInjection;
using SchoolGether.Application.Academic;
using SchoolGether.Application.Coursework;
using SchoolGether.Application.Learning;
using SchoolGether.Domain.Audit;
using SchoolGether.Domain.Coursework;
using SchoolGether.Domain.Institutions;
using SchoolGether.Infrastructure.Academic;
using SchoolGether.Infrastructure.Persistence;

namespace SchoolGether.Infrastructure.Coursework;

public static class CourseworkDependencyInjection
{
    public static IServiceCollection AddCoursework(this IServiceCollection services) => services.AddScoped<CourseworkService>().AddScoped<CourseworkStore>().AddScoped<ICourseworkStore>(s => s.GetRequiredService<CourseworkStore>()).AddScoped<ICourseworkFileStore>(s => s.GetRequiredService<CourseworkStore>()).AddScoped<ICourseworkFileUsageDirectory, CourseworkFileUsageDirectory>().AddScoped<ICourseworkContextDirectory, CourseworkContextDirectory>();
}
internal static class CourseworkColumns
{
    public static void Configure<T>(EntityTypeBuilder<T> b) where T : class
    {
        b.Property<string>("FileKey").HasMaxLength(32); b.Property<string>("FileName").HasMaxLength(180); b.Property<string>("FileContentType").HasMaxLength(120); b.Property<string>("FileHash").HasMaxLength(64);
        foreach (var p in b.Metadata.GetProperties())
        {
            p.SetColumnName(string.Concat(p.Name.Select((ch, i) => char.IsUpper(ch) && i > 0 ? "_" + char.ToLowerInvariant(ch) : char.ToLowerInvariant(ch).ToString())));
            if (p.ClrType == typeof(DateTime) || p.ClrType == typeof(DateTime?)) p.SetValueConverter(new ValueConverter<DateTime, DateTime>(v => v, v => DateTime.SpecifyKind(v, DateTimeKind.Utc)));
        }
    }
}
internal sealed class CourseworkTaskConfiguration : IEntityTypeConfiguration<CourseworkTask>
{
    public void Configure(EntityTypeBuilder<CourseworkTask> b)
    {
        b.ToTable("coursework_task"); b.HasKey(x => x.Id); b.Property(x => x.AcademicYear).HasMaxLength(9); b.Property(x => x.Title).HasMaxLength(200); b.Property(x => x.Instructions).HasMaxLength(8000).HasColumnType("text"); b.Property(x => x.CreateHash).HasMaxLength(64); b.Property(x => x.RowVersion).IsConcurrencyToken();
        b.HasAlternateKey(x => new { x.InstitutionId, x.Id }); b.HasIndex(x => new { x.InstitutionId, x.TeacherId, x.ClientId }).IsUnique(); b.HasIndex(x => new { x.InstitutionId, x.AcademicYear, x.CourseId, x.ClassId, x.UnitId });
        b.HasOne<Institution>().WithMany().HasForeignKey(x => x.InstitutionId).OnDelete(DeleteBehavior.Restrict); CourseworkColumns.Configure(b);
    }
}
internal sealed class CourseworkSubmissionConfiguration : IEntityTypeConfiguration<CourseworkSubmission>
{
    public void Configure(EntityTypeBuilder<CourseworkSubmission> b)
    {
        b.ToTable("coursework_submission"); b.HasKey(x => x.Id); b.Property(x => x.Text).HasMaxLength(8000).HasColumnType("text"); b.Property(x => x.Feedback).HasMaxLength(8000).HasColumnType("text"); b.Property(x => x.RowVersion).IsConcurrencyToken();
        b.HasIndex(x => new { x.InstitutionId, x.TaskId, x.StudentId }).IsUnique(); b.HasOne<Institution>().WithMany().HasForeignKey(x => x.InstitutionId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<CourseworkTask>().WithMany().HasForeignKey(x => new { x.InstitutionId, x.TaskId }).HasPrincipalKey(x => new { x.InstitutionId, x.Id }).OnDelete(DeleteBehavior.Restrict); CourseworkColumns.Configure(b);
    }
}
internal sealed class CourseworkWriteScope(SchoolGetherDbContext db, CourseworkScope scope)
{
    readonly Guid transaction = db.Database.CurrentTransaction?.TransactionId ?? throw new InvalidOperationException("CourseworkTransactionRequired");
    object? bound;
    internal void Bind(CourseworkScope s, object entity)
    {
        if (!ReferenceEquals(s, scope) || bound is not null || db.Database.CurrentTransaction?.TransactionId != transaction) throw new InvalidOperationException("CourseworkWriteDenied");
        if (entity is CourseworkTask t && (scope.Role != "Teacher" || t.InstitutionId != scope.InstitutionId || t.TeacherId != scope.ActorId || scope.TaskId is int id && id != t.Id)) throw new InvalidOperationException("CourseworkWriteDenied");
        if (entity is CourseworkSubmission p && (p.InstitutionId != scope.InstitutionId || p.TaskId != scope.TaskId || scope.Role == "Student" && p.StudentId != scope.ActorId)) throw new InvalidOperationException("CourseworkWriteDenied");
        bound = entity;
    }
    internal bool Allows(EntityEntry e)
    {
        if (bound is null || db.Database.CurrentTransaction?.TransactionId != transaction) return false;
        if (e.Entity is AuditEntry a)
        {
            var target = bound is CourseworkTask t ? t.ClientId.ToString("D") : $"{((CourseworkSubmission)bound).TaskId}:{((CourseworkSubmission)bound).StudentId}";
            return e.State == EntityState.Added && a.ActorId == scope.ActorId && a.InstitutionId == scope.InstitutionId && a.Action == "coursework." + scope.Operation && a.Target == "coursework:" + target && a.Result == "success";
        }
        if (!ReferenceEquals(e.Entity, bound)) return false;
        if (bound is CourseworkTask task)
        {
            if (task.InstitutionId != scope.InstitutionId || task.TeacherId != scope.ActorId || scope.Role != "Teacher") return false;
            if (e.State == EntityState.Added) return scope.Operation == "create" && task.RowVersion == 1 && !task.IsPublished && !task.IsArchived;
            if (e.State != EntityState.Modified || (int)e.Property("InstitutionId").OriginalValue! != scope.InstitutionId || (int)e.Property("TeacherId").OriginalValue! != scope.ActorId || (bool)e.Property("IsArchived").OriginalValue! || (long)e.Property("RowVersion").OriginalValue! + 1 != task.RowVersion) return false;
            if (scope.Operation == "task-file" && (bool)e.Property("IsPublished").OriginalValue!) return false;
            var allowed = scope.Operation switch { "task-file" => new[] { "FileKey", "FileName", "FileContentType", "FileHash", "FileSize", "FileClientId", "UpdatedAt", "RowVersion" }, "update" => new[] { "Title", "Instructions", "DueAtUtc", "UpdatedAt", "RowVersion" }, "publish" => new[] { "IsPublished", "UpdatedAt", "RowVersion" }, "archive" => new[] { "IsArchived", "UpdatedAt", "RowVersion" }, _ => [] };
            return allowed.Length > 0 && e.Properties.Where(x => x.IsModified).All(x => allowed.Contains(x.Metadata.Name));
        }
        if (bound is not CourseworkSubmission sub || sub.InstitutionId != scope.InstitutionId || sub.TaskId != scope.TaskId) return false;
        if (e.State == EntityState.Added) return scope.Operation == "save" && scope.Role == "Student" && sub.StudentId == scope.ActorId && sub.RowVersion == 1 && sub.SubmittedAt is null;
        if (e.State != EntityState.Modified || (int)e.Property("InstitutionId").OriginalValue! != scope.InstitutionId || (int)e.Property("TaskId").OriginalValue! != scope.TaskId || (int)e.Property("StudentId").OriginalValue! != sub.StudentId || (long)e.Property("RowVersion").OriginalValue! + 1 != sub.RowVersion) return false;
        if (scope.Operation == "submission-file" && e.Property("SubmittedAt").OriginalValue is not null) return false;
        var fields = scope.Operation switch { "submission-file" when scope.Role == "Student" && sub.StudentId == scope.ActorId => new[] { "FileKey", "FileName", "FileContentType", "FileHash", "FileSize", "FileClientId", "UpdatedAt", "RowVersion" }, "save" when scope.Role == "Student" && sub.StudentId == scope.ActorId => new[] { "Text", "UpdatedAt", "RowVersion" }, "submit" when scope.Role == "Student" && sub.StudentId == scope.ActorId => new[] { "SubmittedAt", "SubmitClientId", "IsLate", "UpdatedAt", "RowVersion" }, "feedback" when scope.Role == "Teacher" => new[] { "Feedback", "UpdatedAt", "RowVersion" }, _ => [] };
        return fields.Length > 0 && e.Properties.Where(x => x.IsModified).All(x => fields.Contains(x.Metadata.Name));
    }
}
internal sealed class CourseworkStore(SchoolGetherDbContext db, ILearningFileUsageDirectory learningUsage, ICourseworkFileUsageDirectory courseworkUsage) : ICourseworkStore, ICourseworkFileStore
{
    public bool WriteOutcomeUncertain { get; private set; }
    public async Task LockQuotaAsync(CourseworkScope s, CancellationToken ct)
    {
        if (db.Database.CurrentTransaction is null) throw new InvalidOperationException("CourseworkTransactionRequired");
        if (db.Database.ProviderName != "Microsoft.EntityFrameworkCore.Sqlite") await db.Database.SqlQuery<int>($"SELECT id AS Value FROM institution WHERE id={s.InstitutionId} FOR UPDATE").ToArrayAsync(ct);
    }
    public async Task<long> UsageAsync(CourseworkScope s, CancellationToken ct) => await learningUsage.UsageAsync(s.InstitutionId, ct) + await courseworkUsage.UsageAsync(s.InstitutionId, ct);
    public async Task<(IReadOnlyList<CourseworkTask> Items, int Total)> ListAsync(CourseworkScope s, string year, int? unitId, IReadOnlyList<LearningContext> contexts, int page, int size, CancellationToken ct)
    {
        var parameter = Expression.Parameter(typeof(CourseworkTask), "p"); Expression filter = Expression.Constant(false);
        foreach (var c in contexts) { var term = Expression.AndAlso(Expression.AndAlso(Expression.Equal(Expression.Property(parameter, nameof(CourseworkTask.CourseId)), Expression.Constant(c.CourseId)), Expression.Equal(Expression.Property(parameter, nameof(CourseworkTask.ClassId)), Expression.Constant(c.ClassId))), Expression.Equal(Expression.Property(parameter, nameof(CourseworkTask.UnitId)), Expression.Constant(c.UnitId))); filter = Expression.OrElse(filter, term); }
        var q = db.CourseworkTasks.AsNoTracking().Where(x => x.InstitutionId == s.InstitutionId && x.AcademicYear == year && !x.IsArchived && (!unitId.HasValue || x.UnitId == unitId)).Where(Expression.Lambda<Func<CourseworkTask, bool>>(filter, parameter));
        q = s.Role == "Teacher" ? q.Where(x => x.TeacherId == s.ActorId) : q.Where(x => x.IsPublished);
        return (await q.OrderByDescending(x => x.Id).Skip((page - 1) * size).Take(size).ToArrayAsync(ct), await q.CountAsync(ct));
    }
    public async Task<CourseworkTask?> FindTaskAsync(CourseworkScope s, int id, CancellationToken ct)
    {
        if (db.Database.CurrentTransaction is not null && db.Database.ProviderName != "Microsoft.EntityFrameworkCore.Sqlite") await db.Database.SqlQuery<int>($"SELECT id AS Value FROM coursework_task WHERE institution_id={s.InstitutionId} AND id={id} FOR UPDATE").ToArrayAsync(ct);
        var task = await db.CourseworkTasks.SingleOrDefaultAsync(x => x.InstitutionId == s.InstitutionId && x.Id == id, ct);
        if (task is not null && db.Database.CurrentTransaction is not null && s.Operation is "task-file" or "submission-file")
        {
            if (db.Database.ProviderName == "Microsoft.EntityFrameworkCore.Sqlite") await db.Entry(task).ReloadAsync(ct);
            else
            {
                var fresh = (await db.CourseworkTasks.FromSqlInterpolated($"SELECT * FROM coursework_task WHERE institution_id={s.InstitutionId} AND id={id} FOR UPDATE").IgnoreQueryFilters().AsNoTracking().ToArrayAsync(ct)).SingleOrDefault();
                if (fresh is null) return null;
                db.Entry(task).CurrentValues.SetValues(fresh); db.Entry(task).OriginalValues.SetValues(fresh);
            }
        }
        return task;
    }
    public Task<CourseworkTask?> FindByKeyAsync(CourseworkScope s, Guid key, CancellationToken ct) => db.CourseworkTasks.SingleOrDefaultAsync(x => x.InstitutionId == s.InstitutionId && x.TeacherId == s.ActorId && x.ClientId == key, ct);
    public async Task<CourseworkSubmission?> FindSubmissionAsync(CourseworkScope s, int id, int student, CancellationToken ct)
    {
        var p = await db.CourseworkSubmissions.SingleOrDefaultAsync(x => x.InstitutionId == s.InstitutionId && x.TaskId == id && x.StudentId == student, ct);
        if (p is not null && db.Database.CurrentTransaction is not null && s.Operation == "submission-file")
        {
            if (db.Database.ProviderName == "Microsoft.EntityFrameworkCore.Sqlite") await db.Entry(p).ReloadAsync(ct);
            else
            {
                var fresh = (await db.CourseworkSubmissions.FromSqlInterpolated($"SELECT * FROM coursework_submission WHERE institution_id={s.InstitutionId} AND task_id={id} AND student_id={student} FOR UPDATE").IgnoreQueryFilters().AsNoTracking().ToArrayAsync(ct)).SingleOrDefault();
                if (fresh is null) return null;
                db.Entry(p).CurrentValues.SetValues(fresh); db.Entry(p).OriginalValues.SetValues(fresh);
            }
        }
        return p;
    }
    public async Task<(IReadOnlyList<CourseworkSubmission> Items, int Total)> SubmissionsAsync(CourseworkScope s, int id, IReadOnlyCollection<int> studentIds, int page, int size, CancellationToken ct)
    {
        var query = db.CourseworkSubmissions.AsNoTracking().Where(x => x.InstitutionId == s.InstitutionId && x.TaskId == id && x.SubmittedAt != null && studentIds.Contains(x.StudentId));
        var total = await query.CountAsync(ct);
        var items = await query.OrderBy(x => x.Id).Skip((page - 1) * size).Take(size).ToArrayAsync(ct);
        return (items, total);
    }
    public void Bind(CourseworkScope s, object p) => (db.CourseworkScope ?? throw new InvalidOperationException("CourseworkWriteDenied")).Bind(s, p);
    public void Add(CourseworkScope s, CourseworkTask p) { Bind(s, p); db.CourseworkTasks.Add(p); }
    public void Add(CourseworkScope s, CourseworkSubmission p) { Bind(s, p); db.CourseworkSubmissions.Add(p); }
    public async Task<T> ExecuteAsync<T>(CourseworkScope s, Func<CancellationToken, Task<T>> action, CancellationToken ct)
    {
        if (db.Database.CurrentTransaction is not null || db.CourseworkScope is not null) throw new InvalidOperationException("CourseworkWriteDenied");
        WriteOutcomeUncertain = false;
        await using var tx = await db.Database.BeginTransactionAsync(ct); db.CourseworkScope = new(db, s);
        try { var result = await action(ct); await db.SaveChangesAsync(ct); WriteOutcomeUncertain = true; await tx.CommitAsync(ct); WriteOutcomeUncertain = false; return result; }
        catch (DbUpdateConcurrencyException) { await tx.RollbackAsync(CancellationToken.None); db.ChangeTracker.Clear(); throw new CourseworkException("VersionConflict"); }
        catch (MySql.Data.MySqlClient.MySqlException e) when (e.Number is 1213 or 1205) { await tx.RollbackAsync(CancellationToken.None); db.ChangeTracker.Clear(); throw new CourseworkException("VersionConflict"); }
        catch (DbUpdateException e) when (e.InnerException is MySql.Data.MySqlClient.MySqlException { Number: 1062 or 1213 or 1205 } || e.InnerException?.GetType().FullName == "Microsoft.Data.Sqlite.SqliteException") { await tx.RollbackAsync(CancellationToken.None); db.ChangeTracker.Clear(); throw new CourseworkException("VersionConflict"); }
        catch { await tx.RollbackAsync(CancellationToken.None); db.ChangeTracker.Clear(); throw; }
        finally { db.CourseworkScope = null; }
    }
}
