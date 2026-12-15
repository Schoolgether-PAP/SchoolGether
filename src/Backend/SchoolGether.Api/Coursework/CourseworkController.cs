using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;
using SchoolGether.Application.Coursework;
using SchoolGether.Contracts.Coursework;
using SchoolGether.Domain.Coursework;
namespace SchoolGether.Api.Coursework;
[ApiController, Authorize, Route("api/v1/coursework")]
public sealed class CourseworkController(CourseworkService service) : ControllerBase
{
    [HttpGet("activity")]
    public async Task<CourseworkActivityResponse> Activity([FromQuery] string academicYear, CancellationToken ct)
    {
        var result = await service.ActivityAsync(academicYear, ct);
        Response.Headers.CacheControl = "no-store, private";
        static CourseworkActivityItemResponse Item(CourseworkActivityItem x) => new(x.TaskId, x.Title, x.ClassName, x.UnitName,
            x.DueAtUtc, x.IsDraft, x.PendingReviews, x.AssessmentNumber, x.AssessmentLabel, x.Feedback,
            x.Scale is { } scale ? new(scale.Kind, scale.Name, scale.Minimum, scale.Maximum, scale.DecimalPlaces, scale.Labels) : null);
        return new(result.AcademicYear, result.GeneratedAtUtc, result.PendingCount, result.OverdueCount, result.ReviewCount,
            result.ResultCount, result.Pending.Select(Item).ToArray(), result.Reviews.Select(Item).ToArray(), result.Results.Select(Item).ToArray());
    }
    [HttpGet("{id:int}/submissions/{studentId:int}/assessment")] public async Task<CourseworkSubmissionResponse> GetAssessment(int id,int studentId,CancellationToken ct)=>Map(await service.GetAssessmentAsync(id,studentId,ct));
    [HttpGet("{id:int}")] public async Task<CourseworkResponse> Get(int id,CancellationToken ct)=>Map(await service.GetTaskAsync(id,ct));
    [HttpPut("{id:int}/assessment-scale")] public async Task<CourseworkResponse> Scale(int id,CourseworkScaleRequest r,CancellationToken ct)=>Map(await service.ConfigureScaleAsync(id,r.RowVersion,r.Scale is null ? null : CourseworkScale.Create(r.Scale.Kind,r.Scale.Name,r.Scale.Minimum,r.Scale.Maximum,r.Scale.DecimalPlaces,r.Scale.Labels),ct));
    [HttpPut("{id:int}/submissions/{studentId:int}/assessment")] public async Task<CourseworkSubmissionResponse> Assess(int id,int studentId,CourseworkAssessmentRequest r,CancellationToken ct)=>Map(await service.AssessAsync(id,studentId,r.RowVersion,r.Number,r.Label,r.Feedback,false,ct));
    [HttpPost("{id:int}/submissions/{studentId:int}/assessment/remove")] public async Task<CourseworkSubmissionResponse> RemoveAssessment(int id,int studentId,CourseworkVersionRequest r,CancellationToken ct)=>Map(await service.AssessAsync(id,studentId,r.RowVersion,null,null,null,true,ct));
    [HttpGet]
    public async Task<CourseworkPageResponse> List([FromQuery] string academicYear, [FromQuery] int? unitId,
        [FromQuery] int page = 1, [FromQuery] int pageSize = 30, CancellationToken ct = default,
        [FromQuery] int? classId = null, [FromQuery] string? search = null, [FromQuery] string? status = null,
        [FromQuery] bool allYears = false, [FromQuery] string? deadline = null, [FromQuery] string? orderBy = null)
    {
        var result = await service.ListAsync(academicYear, unitId, page, pageSize, ct, classId, search, status, allYears, deadline, orderBy);
        var metadata = result.Search;
        var summary = metadata.Summary;
        return new(result.Items.Select(x => Map(x) with { StudentStatus = result.StudentStatuses?.GetValueOrDefault(x.Id) }).ToArray(), result.Total, page, pageSize, service.FilesEnabled,
            new(metadata.Contexts.Select(c => new SchoolGether.Contracts.Learning.LearningContextResponse(c.CourseId,
                    c.CourseName, c.ClassId, c.ClassName, c.UnitId, c.UnitName, c.StudyYear, c.AcademicYear)).ToArray(),
                metadata.Subjects.Select(x => new CourseworkFacetResponse(x.Id, x.Name, x.Count)).ToArray(),
                metadata.Classes.Select(x => new CourseworkFacetResponse(x.Id, x.Name, x.Count)).ToArray(), metadata.Years,
                new(summary.DraftCount, summary.ActiveCount, summary.DueThisWeekCount, summary.PendingReviewCount, summary.PendingReviewTaskCount)));
    }
    [HttpPost] public async Task<IActionResult> Create(CreateCourseworkRequest r, CancellationToken ct) => StatusCode(201, Map(await service.CreateAsync(new(r.ClientId, r.CourseId, r.ClassId, r.UnitId, r.AcademicYear, r.Title, r.Instructions, r.DueAtUtc), ct)));
    [HttpPut("{id:int}")] public async Task<CourseworkResponse> Update(int id, UpdateCourseworkRequest r, CancellationToken ct) => Map(await service.ChangeAsync(id, r.RowVersion, "update", r.Title, r.Instructions, r.DueAtUtc, ct));
    [HttpPost("{id:int}/publish")] public async Task<CourseworkResponse> Publish(int id, CourseworkVersionRequest r, CancellationToken ct) => Map(await service.ChangeAsync(id, r.RowVersion, "publish", null, null, default, ct));
    [HttpPost("{id:int}/archive")] public async Task<CourseworkResponse> Archive(int id, CourseworkVersionRequest r, CancellationToken ct) => Map(await service.ChangeAsync(id, r.RowVersion, "archive", null, null, default, ct));
    [HttpGet("{id:int}/submission")] public async Task<IActionResult> Submission(int id, CancellationToken ct) { var p = await service.SubmissionAsync(id, ct); return p is null ? NotFound() : Ok(Map(p)); }
    [HttpPut("{id:int}/submission")] public async Task<CourseworkSubmissionResponse> Save(int id, SaveCourseworkSubmissionRequest r, CancellationToken ct) => Map(await service.SaveAsync(id, r.RowVersion, r.Text, ct));
    [HttpPost("{id:int}/submission/submit")] public async Task<CourseworkSubmissionResponse> Submit(int id, SubmitCourseworkRequest r, CancellationToken ct) => Map(await service.SubmitAsync(id, r.RowVersion, r.ClientId, ct));
    [HttpGet("{id:int}/submissions")] public async Task<CourseworkSubmissionPageResponse> Submissions(int id, [FromQuery] int page = 1, [FromQuery] int pageSize = 30, CancellationToken ct = default) { var result = await service.SubmissionsAsync(id, page, pageSize, ct); return new(result.Items.Select(x => Map(x.Submission) with { StudentName = x.StudentName }).ToArray(), result.Total, page, pageSize); }
    [HttpPut("{id:int}/submissions/{studentId:int}/feedback")] public async Task<CourseworkSubmissionResponse> Feedback(int id, int studentId, CourseworkFeedbackRequest r, CancellationToken ct) => Map(await service.FeedbackAsync(id, studentId, r.RowVersion, r.Text, ct));
    [HttpPost("{id:int}/file"), RequestSizeLimit(11 * 1024 * 1024), RequestFormLimits(MultipartBodyLengthLimit = 11 * 1024 * 1024)]
    public async Task<CourseworkResponse> AttachTask(int id, [FromForm] SchoolGether.Api.Learning.MaterialFileUpload r, CancellationToken ct)
    { ValidateFile(r); await using var stream = r.File!.OpenReadStream(); return Map((CourseworkTask)await service.AttachAsync(id, false, r.RowVersion, r.ClientId, r.File.FileName, stream, ct)); }
    [HttpPost("{id:int}/submission/file"), RequestSizeLimit(11 * 1024 * 1024), RequestFormLimits(MultipartBodyLengthLimit = 11 * 1024 * 1024)]
    public async Task<CourseworkSubmissionResponse> AttachSubmission(int id, [FromForm] SchoolGether.Api.Learning.MaterialFileUpload r, CancellationToken ct)
    { ValidateFile(r); await using var stream = r.File!.OpenReadStream(); return Map((CourseworkSubmission)await service.AttachAsync(id, true, r.RowVersion, r.ClientId, r.File.FileName, stream, ct)); }
    [HttpGet("{id:int}/file")] public Task<IActionResult> DownloadTask(int id, CancellationToken ct) => Download(id, null, false, ct);
    [HttpGet("{id:int}/submission/file")] public Task<IActionResult> DownloadOwnSubmission(int id, CancellationToken ct) => Download(id, null, true, ct);
    [HttpGet("{id:int}/submissions/{studentId:int}/file")] public Task<IActionResult> DownloadSubmission(int id, int studentId, CancellationToken ct) => Download(id, studentId, false, ct);
    async Task<IActionResult> Download(int id, int? studentId, bool own, CancellationToken ct)
    {
        var file = await service.DownloadFileAsync(id, studentId, own, ct);
        Response.Headers.CacheControl = "no-store, private"; Response.Headers["X-Content-Type-Options"] = "nosniff";
        return File(file.Content, file.ContentType, file.Name, enableRangeProcessing: false);
    }
    static void ValidateFile(SchoolGether.Api.Learning.MaterialFileUpload r) { if (r.File is null || r.File.Length == 0) throw new CourseworkException("InvalidFile"); if (r.File.Length > 10 * 1024 * 1024) throw new CourseworkException("FileTooLarge"); }
    static SchoolGether.Contracts.Learning.LearningMaterialFileResponse? MapFile(ICourseworkFile f) => f.FileKey is null ? null : new(f.FileName!, f.FileContentType!, f.FileSize!.Value);
    static CourseworkResponse Map(CourseworkTask t) => new(t.Id, t.ClientId, t.CourseId, t.ClassId, t.UnitId, t.AcademicYear, t.Title, t.Instructions, t.DueAtUtc, t.IsPublished, t.IsArchived, t.RowVersion, MapFile(t), t.Scale is { } scale ? new(scale.Kind,scale.Name,scale.Minimum,scale.Maximum,scale.DecimalPlaces,scale.Labels) : null);
    static CourseworkSubmissionResponse Map(CourseworkSubmission p) => new(p.StudentId, p.Text, p.SubmittedAt, p.IsLate, p.Feedback, p.RowVersion, File: MapFile(p), AssessmentNumber:p.AssessmentNumber, AssessmentLabel:p.AssessmentLabel);
}
public sealed class CourseworkMessages;
public sealed class CourseworkExceptionHandler(IProblemDetailsService problems, IStringLocalizer<CourseworkMessages> messages) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext context, Exception exception, CancellationToken ct)
    {
        if (exception is not CourseworkException e) return false;
        var status = e.Code switch { "InvalidSession" => 401, "Forbidden" => 403, "NotFound" => 404, "FilesDisabled" => 503, "FileTooLarge" => 413, "VersionConflict" or "StateConflict" or "FileQuotaExceeded" => 409, _ => 400 };
        context.Response.StatusCode = status;
        var title = messages[e.Code].ResourceNotFound ? messages["InvalidInput"].Value : messages[e.Code].Value;
        return await problems.TryWriteAsync(new ProblemDetailsContext { HttpContext = context, ProblemDetails = new() { Status = status, Title = title } });
    }
}
