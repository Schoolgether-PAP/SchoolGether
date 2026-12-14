using System.Linq.Expressions;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using SchoolGether.Application.Coursework;
using SchoolGether.Domain.Coursework;
using SchoolGether.Infrastructure.Persistence;

namespace SchoolGether.Infrastructure.Coursework;

internal sealed class CourseworkActivityStore(SchoolGetherDbContext db) : ICourseworkActivityStore
{
    public async Task<CourseworkActivity> ReadAsync(CourseworkScope scope, string year, DateTime now,
        IReadOnlyList<CourseworkActivityContext> contexts, CancellationToken ct)
    {
        var tasks = db.CourseworkTasks.AsNoTracking().Where(t => t.InstitutionId == scope.InstitutionId &&
            t.AcademicYear == year && !t.IsArchived && t.IsPublished).Where(ContextFilter<CourseworkTask>(contexts, false));
        if (scope.Role == "Teacher") tasks = tasks.Where(t => t.TeacherId == scope.ActorId);
        var submissions = db.CourseworkSubmissions.AsNoTracking().Where(p => p.InstitutionId == scope.InstitutionId);
        if (scope.Role == "Teacher")
        {
            var pending = tasks.Where(t => t.DueAtUtc > now);
            var pendingCount = await pending.CountAsync(ct);
            var pendingRows = await pending.OrderBy(t => t.DueAtUtc).ThenBy(t => t.Id).Take(6)
                .Select(t => new Row { TaskId = t.Id, Title = t.Title, CourseId = t.CourseId, ClassId = t.ClassId,
                    UnitId = t.UnitId, DueAtUtc = t.DueAtUtc, ScaleJson = t.AssessmentScaleJson }).ToArrayAsync(ct);
            var outstanding = (from t in tasks
                join p in submissions on t.Id equals p.TaskId
                where p.SubmittedAt != null && (t.AssessmentScaleJson != null
                    ? p.AssessmentNumber == null && p.AssessmentLabel == null
                    : p.Feedback == null || p.Feedback.Trim() == "")
                select new Row { TaskId = t.Id, Title = t.Title, CourseId = t.CourseId, ClassId = t.ClassId,
                    UnitId = t.UnitId, DueAtUtc = t.DueAtUtc, ScaleJson = t.AssessmentScaleJson, StudentId = p.StudentId })
                .Where(ContextFilter<Row>(contexts, true));
            var reviewCount = await outstanding.CountAsync(ct);
            var reviewRows = await outstanding.GroupBy(x => new { x.TaskId, x.Title, x.CourseId, x.ClassId, x.UnitId, x.DueAtUtc, x.ScaleJson })
                .Select(g => new Row { TaskId = g.Key.TaskId, Title = g.Key.Title, CourseId = g.Key.CourseId,
                    ClassId = g.Key.ClassId, UnitId = g.Key.UnitId, DueAtUtc = g.Key.DueAtUtc,
                    ScaleJson = g.Key.ScaleJson, PendingReviews = g.Count() })
                .OrderBy(x => x.DueAtUtc).ThenBy(x => x.TaskId).Take(6).ToArrayAsync(ct);
            return new(year, now, pendingCount, 0, reviewCount, 0, Map(pendingRows), Map(reviewRows), []);
        }
        var own = submissions.Where(p => p.StudentId == scope.ActorId);
        var rows = from t in tasks
            join p in own on t.Id equals p.TaskId into matches
            from p in matches.DefaultIfEmpty()
            select new Row { TaskId = t.Id, Title = t.Title, CourseId = t.CourseId, ClassId = t.ClassId,
                UnitId = t.UnitId, DueAtUtc = t.DueAtUtc, ScaleJson = t.AssessmentScaleJson,
                HasSubmission = p != null, SubmittedAt = p == null ? null : p.SubmittedAt,
                UpdatedAt = p == null ? null : p.UpdatedAt ?? p.SubmittedAt ?? p.CreatedAt,
                AssessmentNumber = p == null ? null : p.AssessmentNumber,
                AssessmentLabel = p == null ? null : p.AssessmentLabel, Feedback = p == null ? null : p.Feedback };
        var studentPending = rows.Where(x => x.SubmittedAt == null);
        var results = rows.Where(x => x.SubmittedAt != null && (x.AssessmentNumber != null || x.AssessmentLabel != null || x.Feedback != null && x.Feedback.Trim() != ""));
        var totalPending = await studentPending.CountAsync(ct);
        var overdue = await studentPending.CountAsync(x => x.DueAtUtc < now, ct);
        var totalResults = await results.CountAsync(ct);
        var studentPendingRows = await studentPending.OrderBy(x => x.DueAtUtc).ThenBy(x => x.TaskId).Take(6).ToArrayAsync(ct);
        var resultRows = await results.OrderByDescending(x => x.UpdatedAt).ThenByDescending(x => x.TaskId).Take(6).ToArrayAsync(ct);
        return new(year, now, totalPending, overdue, 0, totalResults, Map(studentPendingRows), [], Map(resultRows));

        CourseworkActivityItem[] Map(IEnumerable<Row> values) => values.Select(x =>
        {
            var context = contexts.First(c => c.Context.CourseId == x.CourseId && c.Context.ClassId == x.ClassId && c.Context.UnitId == x.UnitId).Context;
            return new CourseworkActivityItem(x.TaskId, x.Title, context.ClassName, context.UnitName, x.DueAtUtc,
                x.HasSubmission && x.SubmittedAt == null, x.PendingReviews, x.AssessmentNumber, x.AssessmentLabel, x.Feedback,
                x.ScaleJson is null ? null : JsonSerializer.Deserialize<CourseworkScale>(x.ScaleJson));
        }).ToArray();
    }

    // Both predicates are translated to SQL. No academic tables or private task/submission bodies are read.
    internal static Expression<Func<T, bool>> ContextFilter<T>(IReadOnlyList<CourseworkActivityContext> contexts, bool roster)
    {
        var row = Expression.Parameter(typeof(T), "row");
        Expression filter = Expression.Constant(false);
        foreach (var allowed in contexts)
        {
            var c = allowed.Context;
            Expression term = Expression.AndAlso(Expression.AndAlso(
                Expression.Equal(Expression.Property(row, "CourseId"), Expression.Constant(c.CourseId)),
                Expression.Equal(Expression.Property(row, "ClassId"), Expression.Constant(c.ClassId))),
                Expression.Equal(Expression.Property(row, "UnitId"), Expression.Constant(c.UnitId)));
            if (roster) term = Expression.AndAlso(term, Expression.Call(typeof(Enumerable), nameof(Enumerable.Contains), [typeof(int)],
                Expression.Constant(allowed.EligibleStudents.ToArray()), Expression.Property(row, "StudentId")));
            filter = Expression.OrElse(filter, term);
        }
        return Expression.Lambda<Func<T, bool>>(filter, row);
    }

    sealed class Row
    {
        public int TaskId { get; set; }
        public string Title { get; set; } = "";
        public int CourseId { get; set; }
        public int ClassId { get; set; }
        public int UnitId { get; set; }
        public DateTime DueAtUtc { get; set; }
        public string? ScaleJson { get; set; }
        public int StudentId { get; set; }
        public bool HasSubmission { get; set; }
        public DateTime? SubmittedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }
        public int PendingReviews { get; set; }
        public decimal? AssessmentNumber { get; set; }
        public string? AssessmentLabel { get; set; }
        public string? Feedback { get; set; }
    }
}
