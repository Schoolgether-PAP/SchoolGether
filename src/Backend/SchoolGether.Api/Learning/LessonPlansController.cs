using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SchoolGether.Application.Learning;
using SchoolGether.Contracts.Learning;
using SchoolGether.Domain.Learning;
namespace SchoolGether.Api.Learning;
[ApiController, Authorize, Route("api/v1/learning/lesson-plans")]
public sealed class LessonPlansController(LessonPlanService service) : ControllerBase
{
    [HttpPost("documents"), RequestSizeLimit(21 * 1024 * 1024), RequestFormLimits(MultipartBodyLengthLimit = 21 * 1024 * 1024)]
    public async Task<IActionResult> CreateDocuments([FromForm] LessonPlanDocumentsUpload upload, CancellationToken ct)
    {
        CreateLessonPlanRequest request;
        try { request = System.Text.Json.JsonSerializer.Deserialize<CreateLessonPlanRequest>(upload.Request, new System.Text.Json.JsonSerializerOptions(System.Text.Json.JsonSerializerDefaults.Web)) ?? throw new System.Text.Json.JsonException(); }
        catch (System.Text.Json.JsonException) { throw new SchoolGether.Domain.Calendar.CalendarException("InvalidInput"); }
        var files = upload.Files.Select(x => new LessonPlanUpload(x.FileName, x.Length, x.OpenReadStream)).ToArray();
        return StatusCode(201, Map(await service.CreateWithDocumentsAsync(new(request.ClientId, request.CourseId, request.ClassId, request.UnitId, request.AcademicYear, request.Title, request.Date, request.Objectives, request.Content, request.Resources, request.IsPublished), files, ct)));
    }
    [HttpGet("{id:int}/documents/{documentId:guid}")]
    public async Task<IActionResult> DownloadDocument(int id, Guid documentId, CancellationToken ct)
    {
        var file = await service.DownloadDocumentAsync(id, documentId, ct);
        Response.Headers.CacheControl = "no-store, private"; Response.Headers["X-Content-Type-Options"] = "nosniff";
        return File(file.Content, file.ContentType, file.Name, enableRangeProcessing: false);
    }
    [HttpGet] public async Task<LessonPlanPageResponse> List([FromQuery] string academicYear, [FromQuery] int page = 1, [FromQuery] int pageSize = 30, CancellationToken ct = default, [FromQuery] string? search = null, [FromQuery] int? classId = null, [FromQuery] int? unitId = null, [FromQuery] bool? isPublished = null, [FromQuery] bool allYears = false) { var result = await service.ListAsync(academicYear, page, pageSize, ct, search, classId, unitId, isPublished, allYears); return new(result.Items.Select(Map).ToArray(), result.Total, page, pageSize, service.FilesEnabled); }
    [HttpGet("{id:int}")] public async Task<LessonPlanResponse> Get(int id, CancellationToken ct) => Map(await service.GetAsync(id, ct));
    [HttpPost] public async Task<IActionResult> Create(CreateLessonPlanRequest r, CancellationToken ct) => StatusCode(201, Map(await service.CreateAsync(new(r.ClientId, r.CourseId, r.ClassId, r.UnitId, r.AcademicYear, r.Title, r.Date, r.Objectives, r.Content, r.Resources, r.IsPublished), ct)));
    [HttpPut("{id:int}")] public async Task<LessonPlanResponse> Update(int id, UpdateLessonPlanRequest r, CancellationToken ct) => Map(await service.ChangeAsync(id, r.RowVersion, new(r.Title, r.Date, r.Objectives, r.Content, r.Resources, r.IsPublished), ct));
    [HttpPost("{id:int}/archive")] public async Task<LessonPlanResponse> Archive(int id, LessonPlanStateRequest r, CancellationToken ct) => Map(await service.ChangeAsync(id, r.RowVersion, null, ct));
    static LessonPlanResponse Map(LessonPlan p) => new(p.Id, p.ClientId, p.CourseId, p.ClassId, p.UnitId, p.AcademicYear, p.Title, p.Date, p.Objectives, p.Content, p.Resources, p.IsArchived, p.RowVersion, p.IsPublished, p.Documents.Select(x => new LessonPlanDocumentResponse(x.Id, x.Name, x.ContentType, x.Size)).ToArray());
}
public sealed class LessonPlanDocumentsUpload { public string Request { get; set; } = ""; public List<IFormFile> Files { get; set; } = []; }
