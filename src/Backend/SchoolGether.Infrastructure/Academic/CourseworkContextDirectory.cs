using Microsoft.EntityFrameworkCore;
using SchoolGether.Application.Academic;
using SchoolGether.Application.Identity;
using SchoolGether.Domain.Identity;
using SchoolGether.Infrastructure.Persistence;

namespace SchoolGether.Infrastructure.Academic;

internal sealed class CourseworkContextDirectory(SchoolGetherDbContext db, ICurrentAccount current, IIdentityStore identities, ILearningContextDirectory contexts, TimeProvider clock) : ICourseworkContextDirectory
{
    public async Task<IReadOnlyDictionary<int, IReadOnlyCollection<int>>> StudentIdsByClassAsync(IReadOnlyList<LearningContext> authorizedContexts, CancellationToken ct)
    {
        if (current.Role != "Teacher" || current.InstitutionId is not int tenant || current.UserId is not int teacher || authorizedContexts.Count == 0)
            return new Dictionary<int, IReadOnlyCollection<int>>();
        // Contexts have already been authorized by Academic for this request. A single
        // projection checks current assignments and active student membership for all of them.
        var eligible = (from e in db.Enrolments.IgnoreQueryFilters().AsNoTracking()
                        join a in db.Assignments.IgnoreQueryFilters().AsNoTracking() on e.ClassId equals a.ClassId
                        join m in db.Members.IgnoreQueryFilters().AsNoTracking() on e.StudentId equals m.UserId
                        join u in db.Users.AsNoTracking() on m.UserId equals u.Id
                        where e.InstitutionId == tenant && a.InstitutionId == tenant && m.InstitutionId == tenant
                            && a.TeacherId == teacher && a.CourseId == e.CourseId && a.AcademicYear == e.AcademicYear && a.StudyYear == e.StudyYear
                            && a.IsActive && a.DeletedAt == null && e.IsActive && e.DeletedAt == null
                            && m.Role == AccountRole.Student && m.DeletedAt == null
                            && u.IsActive && u.DeletedAt == null && !u.IsPlatformAdmin
                        select new RosterRow { CourseId = e.CourseId, ClassId = e.ClassId, UnitId = a.UnitId,
                            AcademicYear = e.AcademicYear, StudentId = u.Id, LockoutEnabled = u.LockoutEnabled, LockoutEnd = u.LockoutEnd })
                        .Where(AuthorizedContextQuery.Match<RosterRow>(authorizedContexts));
        var rows = await eligible.Select(x => new { x.ClassId, x.StudentId, x.LockoutEnabled, x.LockoutEnd }).Distinct().ToArrayAsync(ct);
        // SQLite cannot compare DateTimeOffset in SQL; keep only this minimal metadata
        // projection in memory, using the same account eligibility rule on both providers.
        var now = clock.GetUtcNow();
        return rows.Where(x => !x.LockoutEnabled || x.LockoutEnd is null || x.LockoutEnd <= now)
            .GroupBy(x => x.ClassId).ToDictionary(g => g.Key, g => (IReadOnlyCollection<int>)g.Select(x => x.StudentId).Distinct().ToArray());
    }
    sealed class RosterRow
    {
        public int CourseId { get; set; } public int ClassId { get; set; } public int UnitId { get; set; }
        public string AcademicYear { get; set; } = ""; public int StudentId { get; set; }
        public bool LockoutEnabled { get; set; } public DateTimeOffset? LockoutEnd { get; set; }
    }
    public async Task<IReadOnlyDictionary<int, string>> StudentNamesAsync(int course, int classId, int unit, string year, CancellationToken ct)
    {
        if (current.Role != "Teacher" || current.InstitutionId is not int tenant) return new Dictionary<int, string>();
        var context = (await contexts.ListAsync(year, ct)).SingleOrDefault(x => x.CourseId == course && x.ClassId == classId && x.UnitId == unit);
        if (context is null) return new Dictionary<int, string>();
        // One minimal roster projection. Academic owns enrolment and current membership;
        // no response text or credentials are loaded to authorize a submissions page.
        var rows = await (from e in db.Enrolments.IgnoreQueryFilters().AsNoTracking()
                          join m in db.Members.IgnoreQueryFilters().AsNoTracking() on e.StudentId equals m.UserId
                          join u in db.Users.AsNoTracking() on m.UserId equals u.Id
                          where e.InstitutionId == tenant && m.InstitutionId == tenant && m.Role == AccountRole.Student
                              && e.CourseId == course && e.ClassId == classId && e.AcademicYear == year && e.StudyYear == context.StudyYear
                              && e.IsActive && e.DeletedAt == null && m.DeletedAt == null
                              && u.IsActive && u.DeletedAt == null && !u.IsPlatformAdmin
                          select new { u.Id, m.Name, u.LockoutEnabled, u.LockoutEnd }).ToArrayAsync(ct);
        // SQLite cannot compare DateTimeOffset in SQL. Filter this small metadata
        // projection consistently on both providers before counting/paging submissions.
        var now = clock.GetUtcNow();
        return rows.Where(x => !x.LockoutEnabled || x.LockoutEnd is null || x.LockoutEnd <= now).ToDictionary(x => x.Id, x => x.Name);
    }
    public async Task<bool> StudentHasContextAsync(int course, int group, int unit, string year, int student, bool lockForWrite, CancellationToken ct)
    {
        if (current.InstitutionId is not int tenant || current.UserId is not int actor || current.Role is not ("Teacher" or "Student") || current.Role == "Student" && actor != student) return false;
        if (lockForWrite && db.Database.CurrentTransaction is null) throw new InvalidOperationException("LearningTransactionRequired");
        if (current.Role == "Teacher" && lockForWrite && !await contexts.LockForWriteAsync(course, group, unit, year, ct)) return false;
        var ownContexts = await contexts.ListAsync(year, ct);
        if (!ownContexts.Any(x => x.CourseId == course && x.ClassId == group && x.UnitId == unit)) return false;
        var account = await identities.FindForAuthenticationAsync(student, ct);
        if (account is null || account.Id != student || account.InstitutionId != tenant || account.Role.ToString() != "Student") return false;
        if (lockForWrite && db.Database.ProviderName != "Microsoft.EntityFrameworkCore.Sqlite")
        {
            var now = clock.GetUtcNow().UtcDateTime;
            var locked = await db.Database.SqlQuery<int>($"""
                SELECT e.id AS Value FROM academic_enrolment e
                INNER JOIN academic_class c ON c.id=e.class_id AND c.institution_id=e.institution_id AND c.course_id=e.course_id
                INNER JOIN academic_class_unit l ON l.class_id=c.id AND l.unit_id={unit} AND l.institution_id=e.institution_id
                INNER JOIN academic_course_unit u ON u.id=l.unit_id AND u.institution_id=e.institution_id AND u.course_id=e.course_id
                INNER JOIN academic_course p ON p.id=e.course_id AND p.institution_id=e.institution_id
                INNER JOIN user_account s ON s.id=e.student_id
                INNER JOIN institution_member m ON m.user_id=s.id AND m.institution_id=e.institution_id
                INNER JOIN institution i ON i.id=e.institution_id
                WHERE e.institution_id={tenant} AND e.student_id={student} AND e.course_id={course} AND e.class_id={group} AND e.academic_year={year}
                  AND e.is_active=1 AND e.deleted_at IS NULL AND e.study_year=c.study_year AND c.academic_year=e.academic_year
                  AND c.is_active=1 AND c.deleted_at IS NULL AND l.is_active=1 AND l.deleted_at IS NULL
                  AND u.is_active=1 AND u.deleted_at IS NULL AND u.study_year=c.study_year AND p.is_active=1 AND p.deleted_at IS NULL
                  AND s.is_active=1 AND s.deleted_at IS NULL AND s.is_platform_admin=0
                  AND (s.lockout_enabled=0 OR s.lockout_end IS NULL OR s.lockout_end<={now})
                  AND m.role='Student' AND m.deleted_at IS NULL AND i.deleted_at IS NULL AND i.is_suspended=0
                FOR UPDATE
                """).ToArrayAsync(ct);
            return locked.Length == 1;
        }
        return await db.Enrolments.IgnoreQueryFilters().AnyAsync(e => e.InstitutionId == tenant && e.StudentId == student && e.CourseId == course && e.ClassId == group && e.AcademicYear == year && e.IsActive && e.DeletedAt == null, ct);
    }
}
