using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.Extensions.Localization;
using SchoolGether.Application.Identity;
using Microsoft.AspNetCore.RateLimiting;

namespace SchoolGether.Api.Identity;

[ApiController, Authorize, Route("api/v1/identity/photo")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class ProfilePhotoController(ProfilePhotoService photos) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Get(CancellationToken ct)
    {
        var photo = await photos.ReadAsync(ct);
        Response.Headers.XContentTypeOptions = "nosniff";
        return photo is null ? NotFound() : File(photo.Bytes, photo.ContentType);
    }
    [HttpPut, RequestSizeLimit(ProfilePhotoService.MaximumBytes), EnableRateLimiting("profile-photo-upload")]
    public async Task<IActionResult> Put(CancellationToken ct, [FromQuery] string mode = "crop", [FromQuery] double zoom = 1, [FromQuery] double x = .5, [FromQuery] double y = .5)
    {
        if (Request.ContentLength > ProfilePhotoService.MaximumBytes) throw new ProfilePhotoException("PhotoTooLarge");
        await photos.ReplaceAsync(Request.Body, new(mode, zoom, x, y), ct); return NoContent();
    }
    [HttpDelete]
    public async Task<IActionResult> Delete(CancellationToken ct) { await photos.DeleteAsync(ct); return NoContent(); }
}

public sealed class ProfilePhotoMessages;
public sealed class ProfilePhotoExceptionHandler(IProblemDetailsService problems, IStringLocalizer<ProfilePhotoMessages> messages) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext context, Exception exception, CancellationToken ct)
    {
        if (exception is not ProfilePhotoException failure) return false;
        var status = failure.Code == "PhotoTooLarge" ? StatusCodes.Status413PayloadTooLarge : StatusCodes.Status400BadRequest;
        context.Response.StatusCode = status;
        return await problems.TryWriteAsync(new ProblemDetailsContext { HttpContext = context, ProblemDetails = new() { Status = status, Title = messages[failure.Code] } });
    }
}
