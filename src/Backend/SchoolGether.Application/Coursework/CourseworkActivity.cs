using SchoolGether.Application.Academic;
using SchoolGether.Domain.Coursework;
using SchoolGether.Domain.Institutions;

namespace SchoolGether.Application.Coursework;

public sealed record CourseworkActivityItem(int TaskId, string Title, string ClassName, string UnitName,
    DateTime DueAtUtc, bool IsDraft, int PendingReviews, decimal? AssessmentNumber,
    string? AssessmentLabel, string? Feedback, CourseworkScale? Scale);
public sealed record CourseworkActivity(string AcademicYear, DateTime GeneratedAtUtc, int PendingCount,
    int OverdueCount, int ReviewCount, int ResultCount, IReadOnlyList<CourseworkActivityItem> Pending,
    IReadOnlyList<CourseworkActivityItem> Reviews, IReadOnlyList<CourseworkActivityItem> Results);
public sealed record CourseworkActivityContext(LearningContext Context, IReadOnlyCollection<int> EligibleStudents);
public interface ICourseworkActivityStore
{
    Task<CourseworkActivity> ReadAsync(CourseworkScope scope, string year, DateTime now,
        IReadOnlyList<CourseworkActivityContext> contexts, CancellationToken ct);
}
public sealed partial class CourseworkService
{
    public async Task<CourseworkActivity> ActivityAsync(string year, CancellationToken ct)
    {
        var scope = await Scope("read", null, ct);
        if (!InstitutionProfile.IsValidAcademicYear(year)) throw new CourseworkException("InvalidInput");
        var allowed = await contexts.ListAsync(year, ct);
        var authorized = new List<CourseworkActivityContext>();
        foreach (var context in allowed.DistinctBy(x => (x.CourseId, x.ClassId, x.UnitId)))
        {
            // Academic owns eligibility. Fetch once per context, never once per task.
            var eligible = scope.Role == "Teacher"
                ? (await students.StudentNamesAsync(context.CourseId, context.ClassId, context.UnitId, year, ct)).Keys.ToArray()
                : Array.Empty<int>();
            authorized.Add(new(context, eligible));
        }
        return await (activityStore ?? throw new InvalidOperationException("CourseworkActivityStoreRequired"))
            .ReadAsync(scope, year, clock.GetUtcNow().UtcDateTime, authorized, ct);
    }
}
