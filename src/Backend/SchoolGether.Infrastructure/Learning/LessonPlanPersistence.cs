using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.Extensions.DependencyInjection;
using SchoolGether.Application.Learning;
using SchoolGether.Domain.Audit;
using SchoolGether.Domain.Calendar;
using SchoolGether.Domain.Institutions;
using SchoolGether.Domain.Learning;
using SchoolGether.Infrastructure.Persistence;
namespace SchoolGether.Infrastructure.Learning;
public static class DependencyInjection
{ public static IServiceCollection AddLearningPlans(this IServiceCollection services) => services.AddScoped<LessonPlanService>().AddScoped<ILessonPlanStore, LessonPlanStore>(); }
internal sealed class LessonPlanConfiguration : IEntityTypeConfiguration<LessonPlan>
{
    public void Configure(EntityTypeBuilder<LessonPlan> b)
    {
        b.Ignore(x => x.Documents); b.Property(x => x.DocumentsJson).HasColumnType("text");
        b.Property(x=>x.Date).HasConversion(x=>x.ToDateTime(TimeOnly.MinValue),x=>DateOnly.FromDateTime(x)).HasColumnType("date");
        b.ToTable("learning_lesson_plan"); b.HasKey(x => x.Id); b.Property(x => x.Title).HasMaxLength(200); b.Property(x => x.AcademicYear).HasMaxLength(9); b.Property(x => x.Objectives).HasMaxLength(4000).HasColumnType("text"); b.Property(x => x.Content).HasMaxLength(8000).HasColumnType("text"); b.Property(x => x.Resources).HasMaxLength(4000).HasColumnType("text"); b.Property(x => x.CreateHash).HasMaxLength(64); b.Property(x => x.RowVersion).IsConcurrencyToken(); b.HasIndex(x => new { x.InstitutionId, x.TeacherId, x.ClientId }).IsUnique(); b.HasIndex(x => new { x.InstitutionId, x.TeacherId, x.AcademicYear }); b.HasOne<Institution>().WithMany().HasForeignKey(x => x.InstitutionId).OnDelete(DeleteBehavior.Restrict);
        foreach (var p in b.Metadata.GetProperties()) p.SetColumnName(string.Concat(p.Name.Select((ch, i) => char.IsUpper(ch) && i > 0 ? "_" + char.ToLowerInvariant(ch) : char.ToLowerInvariant(ch).ToString())));
    }
}
internal sealed class LessonPlanWriteScope(SchoolGetherDbContext db, LessonPlanScope scope)
{
    readonly Guid transaction = db.Database.CurrentTransaction?.TransactionId ?? throw new InvalidOperationException("LessonPlanTransactionRequired"); LessonPlan? bound;
    internal void Bind(LessonPlanScope s, LessonPlan p)
    { if (s.IsStudent || !ReferenceEquals(s, scope) || db.Database.CurrentTransaction?.TransactionId != transaction || p.InstitutionId != scope.InstitutionId || p.TeacherId != scope.ActorId || scope.PlanId.HasValue && p.Id != scope.PlanId || bound is not null && !ReferenceEquals(bound, p)) throw new InvalidOperationException("LessonPlanWriteDenied"); bound = p; }
    internal bool Allows(EntityEntry entry)
    {
        if (bound is null || db.Database.CurrentTransaction?.TransactionId != transaction) return false;
        if (entry.Entity is AuditEntry a) return entry.State == EntityState.Added && a.ActorId == scope.ActorId && a.InstitutionId == scope.InstitutionId && a.Action == "learning.plan." + scope.Operation && a.Target == "learning.plan:" + bound.ClientId.ToString("D") && a.Result == "success";
        if (!ReferenceEquals(entry.Entity, bound) || bound.InstitutionId != scope.InstitutionId || bound.TeacherId != scope.ActorId) return false;
        if (entry.State == EntityState.Added) return scope.Operation == "create" && bound.Id == 0 && bound.RowVersion == 1 && !bound.IsArchived;
        if (entry.State != EntityState.Modified || (int)entry.Property("InstitutionId").OriginalValue! != scope.InstitutionId || (int)entry.Property("TeacherId").OriginalValue! != scope.ActorId || (long)entry.Property("RowVersion").OriginalValue! + 1 != bound.RowVersion || (bool)entry.Property("IsArchived").OriginalValue!) return false;
        if (scope.Operation == "update" && bound.IsArchived || scope.Operation == "archive" && !bound.IsArchived || scope.Operation is not ("update" or "archive")) return false;
        var allowed = scope.Operation == "update" ? new[] { "Title", "Date", "Objectives", "Content", "Resources", "IsPublished", "RowVersion", "UpdatedAt" } : new[] { "IsArchived", "RowVersion", "UpdatedAt" };
        return entry.Properties.Where(x => x.IsModified).All(x => allowed.Contains(x.Metadata.Name));
    }
}
internal sealed class LessonPlanStore(SchoolGetherDbContext db, ILearningFileUsageDirectory learningUsage, SchoolGether.Application.Coursework.ICourseworkFileUsageDirectory courseworkUsage, SchoolGether.Application.Conversations.IConversationFileUsageDirectory conversationUsage) : ILessonPlanStore
{
    public bool WriteOutcomeUncertain { get; private set; }
    public async Task LockQuotaAsync(LessonPlanScope s, CancellationToken ct)
    {
        if (db.Database.CurrentTransaction is null) throw new InvalidOperationException("LessonPlanTransactionRequired");
        if (db.Database.ProviderName != "Microsoft.EntityFrameworkCore.Sqlite") await db.Database.SqlQuery<int>($"SELECT id AS Value FROM institution WHERE id={s.InstitutionId} FOR UPDATE").ToArrayAsync(ct);
    }
    public async Task<long> UsageAsync(LessonPlanScope s, CancellationToken ct) => await learningUsage.UsageAsync(s.InstitutionId, ct) + await courseworkUsage.UsageAsync(s.InstitutionId, ct) + await conversationUsage.UsageAsync(s.InstitutionId, ct);
    IQueryable<LessonPlan> Query(LessonPlanScope s) => db.LessonPlans.Where(x => x.InstitutionId == s.InstitutionId && (s.IsStudent ? x.IsPublished && !x.IsArchived : x.TeacherId == s.ActorId));
    public async Task<(IReadOnlyList<LessonPlan> Items, int Total)> ListAsync(LessonPlanScope s, IReadOnlyList<SchoolGether.Application.Academic.LearningContext> contexts, int page, int pageSize, CancellationToken ct, LessonPlanFilter filter)
    {
        var query = Query(s).AsNoTracking().Where(x => !x.IsArchived)
            .Where(SchoolGether.Infrastructure.Academic.AuthorizedContextQuery.Match<LessonPlan>(contexts));
        if (filter.ClassId is int group) query = query.Where(x => x.ClassId == group);
        if (filter.UnitId is int unit) query = query.Where(x => x.UnitId == unit);
        if (filter.IsPublished is bool published) query = query.Where(x => x.IsPublished == published);
        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var term = filter.Search.Trim().ToLowerInvariant();
            query = query.Where(SchoolGether.Infrastructure.Academic.AuthorizedContextQuery.Search<LessonPlan>(contexts, filter.Search.Trim(),
                x => x.Title.ToLower().Contains(term) || x.Objectives != null && x.Objectives.ToLower().Contains(term)
                    || x.Content != null && x.Content.ToLower().Contains(term) || x.Resources != null && x.Resources.ToLower().Contains(term)));
        }
        var total = await query.CountAsync(ct);
        return (await query.OrderBy(x => x.Date).ThenBy(x => x.Id).Skip((page - 1) * pageSize).Take(pageSize).ToArrayAsync(ct), total);
    }
    public Task<LessonPlan?> FindAsync(LessonPlanScope s, int id, CancellationToken ct) => Query(s).SingleOrDefaultAsync(x => x.Id == id, ct);
    public Task<LessonPlan?> FindByKeyAsync(LessonPlanScope s, Guid key, CancellationToken ct) => Query(s).SingleOrDefaultAsync(x => x.ClientId == key, ct);
    public void Bind(LessonPlanScope s, LessonPlan p) => (db.LessonPlanScope ?? throw new InvalidOperationException("LessonPlanWriteDenied")).Bind(s, p);
    public void Add(LessonPlanScope s, LessonPlan p) { Bind(s, p); db.LessonPlans.Add(p); }
    public async Task<T> ExecuteAsync<T>(LessonPlanScope s, Func<CancellationToken, Task<T>> action, CancellationToken ct)
    {
        if (s.IsStudent || s.Operation == "read" || db.LessonPlanScope is not null || db.AssignmentScope is not null || db.EnrolmentScope is not null || db.CalendarScope is not null || db.AcademicScope is not null || db.ClassScope is not null || db.CourseUnitScope is not null || db.SupportScope is not null || db.OnboardingScope is not null) throw new InvalidOperationException("LessonPlanWriteDenied");
        await using var tx = await db.Database.BeginTransactionAsync(ct); db.LessonPlanScope = new(db, s);
        WriteOutcomeUncertain = false;
        try { var result = await action(ct); await db.SaveChangesAsync(ct); WriteOutcomeUncertain = true; await tx.CommitAsync(ct); WriteOutcomeUncertain = false; return result; }
        catch (DbUpdateConcurrencyException) { await tx.RollbackAsync(CancellationToken.None); db.ChangeTracker.Clear(); throw new CalendarException("VersionConflict"); }
        catch (DbUpdateException e) when (e.InnerException is MySql.Data.MySqlClient.MySqlException { Number: 1062 or 1213 or 1205 } || e.InnerException?.GetType().FullName == "Microsoft.Data.Sqlite.SqliteException") { await tx.RollbackAsync(CancellationToken.None); db.ChangeTracker.Clear(); throw new CalendarException("VersionConflict"); }
        catch { await tx.RollbackAsync(CancellationToken.None); db.ChangeTracker.Clear(); throw; }
        finally { db.LessonPlanScope = null; }
    }
}
