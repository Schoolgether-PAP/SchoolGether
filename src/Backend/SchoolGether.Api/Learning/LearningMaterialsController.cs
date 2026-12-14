using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SchoolGether.Application.Learning;
using SchoolGether.Contracts.Learning;
using SchoolGether.Domain.Learning;
namespace SchoolGether.Api.Learning;
[ApiController, Authorize, Route("api/v1/learning/materials")]
public sealed class LearningMaterialsController(LearningMaterialService service) : ControllerBase
{
    [HttpGet("{id:int}")] public async Task<LearningMaterialResponse> Get(int id, CancellationToken ct) => Map(await service.GetAsync(id, ct));
    [HttpGet] public async Task<LearningMaterialPageResponse> List([FromQuery] string academicYear, [FromQuery] int page = 1, [FromQuery] int pageSize = 30, CancellationToken ct = default, [FromQuery] string? search = null, [FromQuery] int? classId = null, [FromQuery] int? unitId = null, [FromQuery] bool? published = null, [FromQuery] bool allYears = false) { var result = await service.ListAsync(academicYear, page, pageSize, ct, new(search, classId, unitId, published), allYears); return new(result.Items.Select(Map).ToArray(), result.Total, page, pageSize, service.FilesEnabled); }
    [HttpPost] public async Task<IActionResult> Create(CreateLearningMaterialRequest r, CancellationToken ct) => StatusCode(201, Map(await service.CreateAsync(new(r.ClientId, r.CourseId, r.ClassId, r.UnitId, r.AcademicYear, r.Title, r.Content, r.Url, r.IsPublished), ct)));
    [HttpPut("{id:int}")] public async Task<LearningMaterialResponse> Update(int id, UpdateLearningMaterialRequest r, CancellationToken ct) => Map(await service.ChangeAsync(id, r.RowVersion, new(r.Title, r.Content, r.Url, r.IsPublished), ct));
    [HttpPost("{id:int}/archive")] public async Task<LearningMaterialResponse> Archive(int id, LearningMaterialStateRequest r, CancellationToken ct) => Map(await service.ChangeAsync(id, r.RowVersion, null, ct));
    [HttpPost("{id:int}/file"), RequestSizeLimit(11 * 1024 * 1024), RequestFormLimits(MultipartBodyLengthLimit = 11 * 1024 * 1024)]
    public async Task<LearningMaterialResponse> Attach(int id, [FromForm] MaterialFileUpload request, CancellationToken ct)
    {
        if (request.File is null || request.File.Length == 0) throw new LearningMaterialException("InvalidFile");
        if (request.File.Length > 10 * 1024 * 1024) throw new LearningMaterialException("FileTooLarge");
        await using var stream = request.File.OpenReadStream();
        return Map(await service.AttachAsync(id, request.RowVersion, request.ClientId, request.File.FileName, stream, ct));
    }
    [HttpGet("{id:int}/file")]
    public async Task<IActionResult> Download(int id, CancellationToken ct)
    {
        var file = await service.DownloadAsync(id, ct);
        Response.Headers.CacheControl = "no-store, private";
        Response.Headers["X-Content-Type-Options"] = "nosniff";
        return File(file.Content, file.ContentType, file.Name, enableRangeProcessing: false);
    }
    static LearningMaterialResponse Map(LearningMaterial p) => new(p.Id, p.ClientId, p.CourseId, p.ClassId, p.UnitId, p.AcademicYear, p.Title, p.Content, p.Url, p.IsPublished, p.IsArchived, p.RowVersion, p.FileKey is null ? null : new(p.FileName!, p.FileContentType!, p.FileSize!.Value));
}
public sealed class MaterialFileUpload { public Guid ClientId { get; set; } public long RowVersion { get; set; } public IFormFile? File { get; set; } }
