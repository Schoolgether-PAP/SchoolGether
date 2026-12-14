using Microsoft.Extensions.Localization;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using SchoolGether.Domain.Learning;
namespace SchoolGether.Api.Learning;
public sealed class LearningMaterialMessages;
public sealed class LearningMaterialExceptionHandler(IProblemDetailsService problems, IStringLocalizer<LearningMaterialMessages> messages) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext context, Exception exception, CancellationToken ct)
    {
        if (exception is not LearningMaterialException e) return false;
        var status = e.Code switch { "InvalidSession" => 401, "Forbidden" => 403, "NotFound" => 404, "FilesDisabled" or "FileUnavailable" => 503, "FileTooLarge" => 413, "VersionConflict" or "StateConflict" or "FileAlreadyAttached" or "FileQuotaExceeded" => 409, _ => 400 }; context.Response.StatusCode = status;
        return await problems.TryWriteAsync(new ProblemDetailsContext { HttpContext = context, ProblemDetails = new() { Status = status, Title = messages[e.Code] } });
    }
}
