using Microsoft.EntityFrameworkCore;
using SchoolGether.Application.Academic;
using SchoolGether.Application.Identity;
using SchoolGether.Domain.Identity;
using SchoolGether.Infrastructure.Persistence;
using System.Runtime.CompilerServices;
namespace SchoolGether.Infrastructure.Academic;

internal static class ConversationLockSql
{
    internal static FormattableString ForServer(FormattableString query, string serverVersion) =>
        serverVersion.Contains("TiDB", StringComparison.OrdinalIgnoreCase)
            ? FormattableStringFactory.Create(query.Format.Replace("FOR SHARE", "FOR UPDATE", StringComparison.Ordinal), query.GetArguments())
            : query;
}

internal sealed class ConversationDirectory(SchoolGetherDbContext db, ICurrentAccount current, IIdentityStore identities, TimeProvider clock) : IConversationDirectory
{
    public async Task<IQueryable<ConversationRecipient>> QueryAsync(CancellationToken ct)
    {
        var account = current.UserId is int actor ? await identities.FindForAuthenticationAsync(actor, ct) : null;
        if (account is null || account.InstitutionId != current.InstitutionId || account.Role.ToString() != current.Role || current.Role is not ("Teacher" or "Student") || current.InstitutionId is not int tenant)
            throw new AcademicException("Forbidden");
        var now = clock.GetUtcNow();
        var users = db.Users.AsNoTracking().Where(u => u.IsActive && u.DeletedAt == null && !u.IsPlatformAdmin);
        if (db.Database.ProviderName == "Microsoft.EntityFrameworkCore.Sqlite") users = users.Where(u => !u.LockoutEnabled || u.LockoutEnd == null);
        else users = users.Where(u => !u.LockoutEnabled || u.LockoutEnd == null || u.LockoutEnd <= now);
        var activeActors = from m in db.Members.IgnoreQueryFilters().AsNoTracking() join u in users on m.UserId equals u.Id join i in db.Institutions.AsNoTracking() on m.InstitutionId equals i.Id where m.UserId == account.Id && m.InstitutionId == tenant && m.DeletedAt == null && m.Role == account.Role && i.DeletedAt == null && !i.IsSuspended select m.Id;
        var members = from m in db.Members.IgnoreQueryFilters().AsNoTracking()
                      join u in users on m.UserId equals u.Id
                      where activeActors.Any() && m.InstitutionId == tenant && m.UserId != account.Id && m.DeletedAt == null
                          && u.IsActive && u.DeletedAt == null && !u.IsPlatformAdmin
                          && (m.Role == AccountRole.Teacher || (account.Role == AccountRole.Teacher && m.Role == AccountRole.Student))
                      select m;
        var links = from a in db.Assignments.IgnoreQueryFilters().AsNoTracking()
                    join e in db.Enrolments.IgnoreQueryFilters().AsNoTracking() on new { a.InstitutionId, a.CourseId, a.ClassId, a.StudyYear, a.AcademicYear } equals new { e.InstitutionId, e.CourseId, e.ClassId, e.StudyYear, e.AcademicYear }
                    join c in db.AcademicClasses.IgnoreQueryFilters().AsNoTracking() on a.ClassId equals c.Id
                    join l in db.ClassUnits.IgnoreQueryFilters().AsNoTracking() on new { a.ClassId, a.UnitId } equals new { l.ClassId, l.UnitId }
                    join u in db.CourseUnits.IgnoreQueryFilters().AsNoTracking() on a.UnitId equals u.Id
                    join p in db.Courses.IgnoreQueryFilters().AsNoTracking() on a.CourseId equals p.Id
                    where a.InstitutionId == tenant && e.InstitutionId == tenant && c.InstitutionId == tenant && l.InstitutionId == tenant && u.InstitutionId == tenant && p.InstitutionId == tenant
                        && a.IsActive && e.IsActive && c.IsActive && l.IsActive && u.IsActive && p.IsActive
                        && a.DeletedAt == null && e.DeletedAt == null && c.DeletedAt == null && l.DeletedAt == null && u.DeletedAt == null && p.DeletedAt == null
                        && c.CourseId == a.CourseId && l.CourseId == a.CourseId && u.CourseId == a.CourseId
                        && c.StudyYear == a.StudyYear && u.StudyYear == a.StudyYear && c.AcademicYear == a.AcademicYear
                    select new { a.TeacherId, e.StudentId };
        if (account.Role == AccountRole.Teacher)
            members = members.Where(m => m.Role == AccountRole.Teacher || links.Any(x => x.TeacherId == account.Id && x.StudentId == m.UserId));
        else
            members = members.Where(m => m.Role == AccountRole.Teacher && links.Any(x => x.StudentId == account.Id && x.TeacherId == m.UserId));
        return members.Select(m => new ConversationRecipient { Id=m.UserId, Name=m.Name });
    }

    public async Task<(IReadOnlyList<ConversationRecipient> Items, int Total)> PageAsync(string search, int page, int size, CancellationToken ct)
    {
        var query = (await QueryAsync(ct)).Where(x => x.Name.ToLower().Contains(search.ToLower()));
        var total = await query.CountAsync(ct);
        var items = await query.OrderBy(x => x.Name).ThenBy(x => x.Id).Skip((page-1)*size).Take(size).ToArrayAsync(ct);
        return (items,total);
    }
    public async Task<bool> LockForWriteAsync(int recipientId, CancellationToken ct)
    {
        if (db.Database.CurrentTransaction is null) throw new InvalidOperationException("ConversationTransactionRequired");
        if (current.InstitutionId is not int tenant || current.UserId is not int actor) return false;
        if (db.Database.ProviderName != "Microsoft.EntityFrameworkCore.Sqlite")
        {
            // MySQL shared locks let independent pairs write concurrently. TiDB rejects
            // shared locks (or silently ignores them when noop functions are enabled),
            // so use real exclusive locks there, preserving revocation atomicity.
            var version = db.Database.GetDbConnection().ServerVersion;
            async Task Lock(FormattableString sql) => await db.Database.SqlQuery<int>(ConversationLockSql.ForServer(sql, version)).ToArrayAsync(ct);
            await Lock($"SELECT id AS Value FROM institution WHERE id={tenant} FOR SHARE");
            await Lock($"SELECT id AS Value FROM user_account WHERE id IN ({actor},{recipientId}) ORDER BY id FOR SHARE");
            await Lock($"SELECT id AS Value FROM institution_member WHERE institution_id={tenant} AND user_id IN ({actor},{recipientId}) ORDER BY user_id FOR SHARE");
            await Lock($"""
                SELECT a.id AS Value FROM academic_assignment a
                JOIN academic_enrolment e ON e.institution_id=a.institution_id AND e.course_id=a.course_id AND e.class_id=a.class_id AND e.study_year=a.study_year AND e.academic_year=a.academic_year
                JOIN academic_class c ON c.id=a.class_id AND c.institution_id=a.institution_id AND c.course_id=a.course_id AND c.study_year=a.study_year AND c.academic_year=a.academic_year
                JOIN academic_class_unit l ON l.institution_id=a.institution_id AND l.class_id=a.class_id AND l.unit_id=a.unit_id AND l.course_id=a.course_id
                JOIN academic_course_unit u ON u.id=a.unit_id AND u.institution_id=a.institution_id AND u.course_id=a.course_id AND u.study_year=a.study_year
                JOIN academic_course p ON p.id=a.course_id AND p.institution_id=a.institution_id
                WHERE a.institution_id={tenant} AND a.teacher_id IN ({actor},{recipientId}) AND e.student_id IN ({actor},{recipientId})
                AND a.is_active=1 AND a.deleted_at IS NULL AND e.is_active=1 AND e.deleted_at IS NULL
                AND c.is_active=1 AND c.deleted_at IS NULL AND l.is_active=1 AND l.deleted_at IS NULL
                AND u.is_active=1 AND u.deleted_at IS NULL AND p.is_active=1 AND p.deleted_at IS NULL
                ORDER BY a.id, e.id LIMIT 1 FOR SHARE
                """);
        }
        return await (await QueryAsync(ct)).AnyAsync(x => x.Id == recipientId, ct);
    }
}
