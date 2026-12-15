using SchoolGether.Contracts.Learning;
namespace SchoolGether.Contracts.Coursework;
public sealed record CreateCourseworkRequest(Guid ClientId, int CourseId, int ClassId, int UnitId, string AcademicYear, string Title, string Instructions, DateTime DueAtUtc);
public sealed record UpdateCourseworkRequest(long RowVersion, string Title, string Instructions, DateTime DueAtUtc);
public sealed record CourseworkVersionRequest(long RowVersion);
public sealed record SaveCourseworkSubmissionRequest(long? RowVersion, string Text);
public sealed record SubmitCourseworkRequest(long RowVersion, Guid ClientId);
public sealed record CourseworkFeedbackRequest(long RowVersion, string Text);
public sealed record CourseworkResponse(int Id, Guid ClientId, int CourseId, int ClassId, int UnitId, string AcademicYear, string Title, string Instructions, DateTime DueAtUtc, bool IsPublished, bool IsArchived, long RowVersion, LearningMaterialFileResponse? File = null, CourseworkScaleResponse? Scale = null, string? StudentStatus = null);
public sealed record CourseworkPageResponse(IReadOnlyList<CourseworkResponse> Items, int Total, int Page, int PageSize, bool FilesEnabled = false, CourseworkSearchMetadataResponse? Search = null);
public sealed record CourseworkSubmissionResponse(int StudentId, string Text, DateTime? SubmittedAt, bool IsLate, string? Feedback, long RowVersion, string? StudentName = null, LearningMaterialFileResponse? File = null, decimal? AssessmentNumber = null, string? AssessmentLabel = null);
public sealed record CourseworkSubmissionPageResponse(IReadOnlyList<CourseworkSubmissionResponse> Items, int Total, int Page, int PageSize);

public sealed record CourseworkFacetResponse(int Id, string Name, int Count);
public sealed record CourseworkSummaryResponse(int DraftCount, int ActiveCount, int DueThisWeekCount, int PendingReviewCount, int PendingReviewTaskCount);
public sealed record CourseworkSearchMetadataResponse(IReadOnlyList<LearningContextResponse> Contexts, IReadOnlyList<CourseworkFacetResponse> Subjects, IReadOnlyList<CourseworkFacetResponse> Classes, IReadOnlyList<string> Years, CourseworkSummaryResponse Summary);
