namespace SchoolGether.Application.Academic;

// Academic owns enrolment checks; consumers never query academic tables themselves.
public interface ICourseworkContextDirectory
{
    // Reuses the authenticated context projection; returns only eligibility metadata in one batch.
    Task<IReadOnlyDictionary<int, IReadOnlyCollection<int>>> StudentIdsByClassAsync(IReadOnlyList<LearningContext> authorizedContexts, CancellationToken ct);
    Task<IReadOnlyDictionary<int, string>> StudentNamesAsync(int courseId, int classId, int unitId, string year, CancellationToken ct);
    Task<bool> StudentHasContextAsync(int courseId, int classId, int unitId, string year, int studentId, bool lockForWrite, CancellationToken ct);
}
