namespace SchoolGether.Contracts.Coursework;

public sealed record CourseworkActivityResponse(string AcademicYear, DateTime GeneratedAtUtc,
    int PendingCount, int OverdueCount, int ReviewCount, int ResultCount,
    IReadOnlyList<CourseworkActivityItemResponse> Pending, IReadOnlyList<CourseworkActivityItemResponse> Reviews,
    IReadOnlyList<CourseworkActivityItemResponse> Results);
public sealed record CourseworkActivityItemResponse(int TaskId, string Title, string ClassName, string UnitName,
    DateTime DueAtUtc, bool IsDraft, int PendingReviews, decimal? AssessmentNumber,
    string? AssessmentLabel, string? Feedback, CourseworkScaleResponse? Scale);
