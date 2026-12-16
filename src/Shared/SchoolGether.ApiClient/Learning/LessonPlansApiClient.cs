using System.Net.Http.Headers;
using System.Net.Http.Json;
using SchoolGether.ApiClient.Identity;
using SchoolGether.Contracts.Learning;
namespace SchoolGether.ApiClient.Learning;
public sealed class LessonPlansApiClient(HttpClient http, IdentitySession session)
{
    public Task<LessonPlanResponse> CreateWithDocumentsAsync(CreateLessonPlanRequest body, IReadOnlyList<LessonPlanUploadDocument> documents, CancellationToken ct = default) => session.ExecuteAuthorizedAsync(async (token, cancellation) =>
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, $"{Path}/documents"); request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        using var form = new MultipartFormDataContent(); form.Add(JsonContent.Create(body), "request");
        foreach (var file in documents)
        {
            if (string.IsNullOrWhiteSpace(file.Name) || file.Name.Length > 180 || file.Name.Any(char.IsControl) || file.Name.IndexOfAny(['/', '\\', ':', '"']) >= 0) throw new ArgumentException("InvalidFile");
            form.Add(new ByteArrayContent(file.Content), "files", file.Name);
        }
        request.Content = form; using var response = await http.SendAsync(request, cancellation);
        return await ApiResponseReader.ReadAsync<LessonPlanResponse>(response, cancellation);
    }, ct);
    public Task<LearningMaterialDownload> DownloadDocumentAsync(int id, Guid documentId, CancellationToken ct = default) => session.ExecuteAuthorizedAsync(async (token, cancellation) =>
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, $"{Path}/{id}/documents/{documentId:D}"); request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        using var response = await http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellation); await ApiResponseReader.EnsureSuccessAsync(response, cancellation);
        await using var source = await response.Content.ReadAsStreamAsync(cancellation); using var target = new MemoryStream(); var buffer = new byte[81920]; int count;
        while ((count = await source.ReadAsync(buffer, cancellation)) != 0) { if (target.Length + count > 10 * 1024 * 1024) throw new IOException("FileTooLarge"); await target.WriteAsync(buffer.AsMemory(0, count), cancellation); }
        return new LearningMaterialDownload(target.ToArray(), response.Content.Headers.ContentType?.MediaType ?? "application/octet-stream");
    }, ct);
    const string Path = "api/v1/learning/lesson-plans";
    public Task<LessonPlanPageResponse> ListAsync(string year, int page = 1, CancellationToken ct = default, string? search = null, int? classId = null, int? unitId = null, bool? isPublished = null, bool allYears = false) => Send<LessonPlanPageResponse>(HttpMethod.Get, $"{Path}?academicYear={Uri.EscapeDataString(year)}&page={page}" + (string.IsNullOrWhiteSpace(search) ? "" : "&search=" + Uri.EscapeDataString(search)) + (classId.HasValue ? "&classId=" + classId.Value : "") + (unitId.HasValue ? "&unitId=" + unitId.Value : "") + (isPublished.HasValue ? "&isPublished=" + isPublished.Value.ToString().ToLowerInvariant() : "") + (allYears ? "&allYears=true" : ""), null, ct);
    public Task<LessonPlanResponse> GetAsync(int id, CancellationToken ct = default) => Send<LessonPlanResponse>(HttpMethod.Get, $"{Path}/{id}", null, ct);
    public Task<LessonPlanResponse> CreateAsync(CreateLessonPlanRequest body, CancellationToken ct = default) => Send<LessonPlanResponse>(HttpMethod.Post, Path, body, ct);
    public Task<LessonPlanResponse> UpdateAsync(int id, UpdateLessonPlanRequest body, CancellationToken ct = default) => Send<LessonPlanResponse>(HttpMethod.Put, $"{Path}/{id}", body, ct);
    public Task<LessonPlanResponse> ArchiveAsync(int id, long version, CancellationToken ct = default) => Send<LessonPlanResponse>(HttpMethod.Post, $"{Path}/{id}/archive", new LessonPlanStateRequest(version), ct);
    Task<T> Send<T>(HttpMethod method, string path, object? body, CancellationToken ct) => session.ExecuteAuthorizedAsync(async (token, cancellation) => { using var request = new HttpRequestMessage(method, path); request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token); if (body is not null) request.Content = JsonContent.Create(body); using var response = await http.SendAsync(request, cancellation); return await ApiResponseReader.ReadAsync<T>(response, cancellation); }, ct);
}
public sealed record LessonPlanUploadDocument(string Name, byte[] Content);
