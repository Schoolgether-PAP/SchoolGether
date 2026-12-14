namespace SchoolGether.Contracts.Coursework;
public sealed record CourseworkScaleResponse(string Kind,string Name,decimal? Minimum=null,decimal? Maximum=null,int? DecimalPlaces=null,IReadOnlyList<string>? Labels=null);
public sealed record CourseworkScaleRequest(long RowVersion,CourseworkScaleResponse? Scale);
public sealed record CourseworkAssessmentRequest(long RowVersion,decimal? Number,string? Label,string? Feedback);
