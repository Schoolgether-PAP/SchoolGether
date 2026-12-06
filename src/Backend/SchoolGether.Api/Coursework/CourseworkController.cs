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
    [HttpGet] public async Task<CourseworkPageResponse> List([FromQuery] string academicYear, [FromQuery] int? unitId, [FromQuery] int page = 1, [FromQuery] int pageSize = 30, CancellationToken ct = default) { var result = await service.ListAsync(academicYear, unitId, page, pageSize, ct); return new(result.Items.Select(Map).ToArray(), result.Total, page, pageSize); }
    [HttpPost] public async Task<IActionResult> Create(CreateCourseworkRequest r, CancellationToken ct) => StatusCode(201, Map(await service.CreateAsync(new(r.ClientId, r.CourseId, r.ClassId, r.UnitId, r.AcademicYear, r.Title, r.Instructions, r.DueAtUtc), ct)));
    [HttpPut("{id:int}")] public async Task<CourseworkResponse> Update(int id, UpdateCourseworkRequest r, CancellationToken ct) => Map(await service.ChangeAsync(id, r.RowVersion, "update", r.Title, r.Instructions, r.DueAtUtc, ct));
    [HttpPost("{id:int}/publish")] public async Task<CourseworkResponse> Publish(int id, CourseworkVersionRequest r, CancellationToken ct) => Map(await service.ChangeAsync(id, r.RowVersion, "publish", null, null, default, ct));
    [HttpPost("{id:int}/archive")] public async Task<CourseworkResponse> Archive(int id, CourseworkVersionRequest r, CancellationToken ct) => Map(await service.ChangeAsync(id, r.RowVersion, "archive", null, null, default, ct));
    [HttpGet("{id:int}/submission")] public async Task<IActionResult> Submission(int id, CancellationToken ct) { var p = await service.SubmissionAsync(id, ct); return p is null ? NotFound() : Ok(Map(p)); }
    [HttpPut("{id:int}/submission")] public async Task<CourseworkSubmissionResponse> Save(int id, SaveCourseworkSubmissionRequest r, CancellationToken ct) => Map(await service.SaveAsync(id, r.RowVersion, r.Text, ct));
    [HttpPost("{id:int}/submission/submit")] public async Task<CourseworkSubmissionResponse> Submit(int id, SubmitCourseworkRequest r, CancellationToken ct) => Map(await service.SubmitAsync(id, r.RowVersion, r.ClientId, ct));
    [HttpGet("{id:int}/submissions")] public async Task<CourseworkSubmissionPageResponse> Submissions(int id, [FromQuery] int page = 1, [FromQuery] int pageSize = 30, CancellationToken ct = default) { var result = await service.SubmissionsAsync(id, page, pageSize, ct); return new(result.Items.Select(x => Map(x.Submission) with { StudentName = x.StudentName }).ToArray(), result.Total, page, pageSize); }
    [HttpPut("{id:int}/submissions/{studentId:int}/feedback")] public async Task<CourseworkSubmissionResponse> Feedback(int id, int studentId, CourseworkFeedbackRequest r, CancellationToken ct) => Map(await service.FeedbackAsync(id, studentId, r.RowVersion, r.Text, ct));
    static CourseworkResponse Map(CourseworkTask t) => new(t.Id, t.ClientId, t.CourseId, t.ClassId, t.UnitId, t.AcademicYear, t.Title, t.Instructions, t.DueAtUtc, t.IsPublished, t.IsArchived, t.RowVersion);
    static CourseworkSubmissionResponse Map(CourseworkSubmission p) => new(p.StudentId, p.Text, p.SubmittedAt, p.IsLate, p.Feedback, p.RowVersion);
}
public sealed class CourseworkMessages;
public sealed class CourseworkExceptionHandler(IProblemDetailsService problems, IStringLocalizer<CourseworkMessages> messages) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext context, Exception exception, CancellationToken ct)
    {
        if (exception is not CourseworkException e) return false;
        var status = e.Code switch { "InvalidSession" => 401, "Forbidden" => 403, "NotFound" => 404, "VersionConflict" or "StateConflict" => 409, _ => 400 };
        context.Response.StatusCode = status;
        var title = messages[e.Code].ResourceNotFound ? messages["InvalidInput"].Value : messages[e.Code].Value;
        return await problems.TryWriteAsync(new ProblemDetailsContext { HttpContext = context, ProblemDetails = new() { Status = status, Title = title } });
    }
}
