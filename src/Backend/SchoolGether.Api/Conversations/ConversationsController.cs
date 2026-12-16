using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;
using SchoolGether.Application.Conversations;
using SchoolGether.Contracts.Conversations;
using SchoolGether.Domain.Conversations;
namespace SchoolGether.Api.Conversations;
[ApiController, Authorize, Route("api/v1/conversations")]
public sealed class ConversationsController(ConversationService service, IStringLocalizer<SchoolGether.Api.ApiMessages> messages) : ControllerBase
{
    [HttpGet] public Task<IActionResult> List([FromQuery] string? search, [FromQuery] int page = 1, [FromQuery] int pageSize = 30, CancellationToken ct = default) => Run(async () => { var p = await service.ListAsync(search, page, pageSize, ct); return Ok(new ConversationPageResponse(p.Items.Select(x => new ConversationResponse(x.Id,x.RecipientId,x.RecipientName,x.CreatedAt)).ToArray(),p.Total,page,pageSize)); });
    [HttpGet("recipients")] public Task<IActionResult> Recipients([FromQuery] string? search, [FromQuery] int page = 1, [FromQuery] int pageSize = 30, CancellationToken ct = default) => Run(async () => { var p = await service.RecipientsAsync(search,page,pageSize,ct); return Ok(new RecipientPageResponse(p.Items.Select(x => new RecipientResponse(x.Id,x.Name)).ToArray(),p.Total,page,pageSize)); });
    [HttpPost] public Task<IActionResult> Open(OpenConversationRequest input, CancellationToken ct) => Run(async () => { var c = await service.OpenAsync(input.RecipientId,input.ClientId,ct); return Ok(new { c.Id }); });
    [HttpGet("operations/{kind}/{key:guid}")] public Task<IActionResult> OperationStatus(string kind,Guid key,[FromQuery] int recipientId,CancellationToken ct) => Run(async()=>Ok(new ConversationOperationStatusResponse(await service.OperationStatusAsync(kind,key,recipientId,ct))));
    [HttpGet("{id:int}/messages")] public Task<IActionResult> Messages(int id, [FromQuery] int? beforeId, [FromQuery] int? afterId, [FromQuery] int pageSize = 30, CancellationToken ct = default) => Run(async () => Ok((await service.MessagesAsync(id,beforeId,afterId,pageSize,ct)).Select(Map).ToArray()));
    [HttpPost("{id:int}/messages")] public Task<IActionResult> Send(int id, SendConversationMessageRequest input, CancellationToken ct) => Run(async () => Ok(Map(await service.SendAsync(id,input.ClientId,input.Text,ct))));
    [HttpPost("{id:int}/messages/file"), RequestSizeLimit(11 * 1024 * 1024), RequestFormLimits(MultipartBodyLengthLimit = 11 * 1024 * 1024)]
    public Task<IActionResult> SendFile(int id, [FromForm] ConversationFileUpload input, CancellationToken ct) => Run(async () =>
    {
        if(input.File is null || input.File.Length==0)throw new SchoolGether.Domain.Learning.LearningMaterialException("InvalidFile");
        if(input.File.Length>10*1024*1024)throw new SchoolGether.Domain.Learning.LearningMaterialException("FileTooLarge");
        await using var stream=input.File.OpenReadStream();
        return Ok(Map(await service.SendFileAsync(id,input.ClientId,input.Text,input.File.FileName,stream,ct)));
    });
    [HttpGet("{id:int}/messages/{messageId:int}/file")]
    public Task<IActionResult> DownloadFile(int id,int messageId,CancellationToken ct)=>Run(async()=>
    {
        var file=await service.DownloadFileAsync(id,messageId,ct);
        Response.Headers.CacheControl="no-store, private";Response.Headers["X-Content-Type-Options"]="nosniff";
        return File(file.Content,file.ContentType,file.Name,enableRangeProcessing:false);
    });
    static ConversationMessageResponse Map(ConversationMessage m) => new(m.Id,m.AuthorId,m.ClientId,m.Text,m.CreatedAt,m.FileKey is null ? null : new(m.FileName!,m.FileContentType!,m.FileSize!.Value));
    async Task<IActionResult> Run(Func<Task<IActionResult>> action)
    {
        try { return await action(); }
        catch (ConversationException e) { var status = e.Code switch { "InvalidInput" => 400, "InvalidSession" => 401, "Forbidden" => 403, "NotFound" => 404, "VersionConflict" => 409, _ => 500 }; return Problem(statusCode: status, title: messages[status switch { 400 => "InvalidField", 401 => "InvalidSession", 403 => "Forbidden", 404 => "NotFound", 409 => "VersionConflict", _ => "UnexpectedError" }]); }
    }
}
public sealed class ConversationFileUpload { public Guid ClientId { get; set; } public string? Text { get; set; } public IFormFile? File { get; set; } }
