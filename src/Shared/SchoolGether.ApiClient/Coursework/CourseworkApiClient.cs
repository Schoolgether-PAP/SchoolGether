using System.Net.Http.Headers;
using System.Net.Http.Json;
using SchoolGether.ApiClient.Identity;
using SchoolGether.Contracts.Coursework;
namespace SchoolGether.ApiClient.Coursework;
public sealed partial class CourseworkApiClient(HttpClient http, IdentitySession session)
{
    const string Path = "api/v1/coursework";
    public Task<CourseworkPageResponse> ListAsync(string year, int? unitId = null, int page = 1, int size = 30, CancellationToken ct = default, int? classId = null, string? search = null, string? status = null, bool allYears = false, string? deadline = null, string? orderBy = null) => Send<CourseworkPageResponse>(HttpMethod.Get, $"{Path}?academicYear={Uri.EscapeDataString(year)}&page={page}&pageSize={size}" + (unitId is int id ? $"&unitId={id}" : "") + (classId is int selectedClass ? $"&classId={selectedClass}" : "") + (string.IsNullOrWhiteSpace(search) ? "" : $"&search={Uri.EscapeDataString(search)}") + (string.IsNullOrWhiteSpace(status) || status == "all" ? "" : $"&status={Uri.EscapeDataString(status)}") + (allYears ? "&allYears=true" : "") + (string.IsNullOrWhiteSpace(deadline) || deadline == "any" ? "" : $"&deadline={Uri.EscapeDataString(deadline)}") + (string.IsNullOrWhiteSpace(orderBy) ? "" : $"&orderBy={Uri.EscapeDataString(orderBy)}"), null, ct);
    public Task<CourseworkResponse> CreateAsync(CreateCourseworkRequest r, CancellationToken ct = default) => Send<CourseworkResponse>(HttpMethod.Post, Path, r, ct);
    public Task<CourseworkResponse> UpdateAsync(int id, UpdateCourseworkRequest r, CancellationToken ct = default) => Send<CourseworkResponse>(HttpMethod.Put, $"{Path}/{id}", r, ct);
    public Task<CourseworkResponse> PublishAsync(int id, long version, CancellationToken ct = default) => Send<CourseworkResponse>(HttpMethod.Post, $"{Path}/{id}/publish", new CourseworkVersionRequest(version), ct);
    public Task<CourseworkResponse> ArchiveAsync(int id, long version, CancellationToken ct = default) => Send<CourseworkResponse>(HttpMethod.Post, $"{Path}/{id}/archive", new CourseworkVersionRequest(version), ct);
    public Task<CourseworkSubmissionResponse> SubmissionAsync(int id, CancellationToken ct = default) => Send<CourseworkSubmissionResponse>(HttpMethod.Get, $"{Path}/{id}/submission", null, ct);
    public Task<CourseworkSubmissionResponse> SaveSubmissionAsync(int id, SaveCourseworkSubmissionRequest r, CancellationToken ct = default) => Send<CourseworkSubmissionResponse>(HttpMethod.Put, $"{Path}/{id}/submission", r, ct);
    public Task<CourseworkSubmissionResponse> SubmitAsync(int id, long version, Guid clientId, CancellationToken ct = default) => Send<CourseworkSubmissionResponse>(HttpMethod.Post, $"{Path}/{id}/submission/submit", new SubmitCourseworkRequest(version, clientId), ct);
    public Task<CourseworkSubmissionPageResponse> SubmissionsAsync(int id, int page = 1, int size = 30, CancellationToken ct = default) => Send<CourseworkSubmissionPageResponse>(HttpMethod.Get, $"{Path}/{id}/submissions?page={page}&pageSize={size}", null, ct);
    public Task<CourseworkSubmissionResponse> FeedbackAsync(int id, int studentId, long version, string text, CancellationToken ct = default) => Send<CourseworkSubmissionResponse>(HttpMethod.Put, $"{Path}/{id}/submissions/{studentId}/feedback", new CourseworkFeedbackRequest(version, text), ct);
    Task<T> Send<T>(HttpMethod method, string path, object? body, CancellationToken ct) => session.ExecuteAuthorizedAsync(async (token, cancellation) => { using var request = new HttpRequestMessage(method, path); request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token); if (body is not null) request.Content = JsonContent.Create(body); using var response = await http.SendAsync(request, cancellation); return await ApiResponseReader.ReadAsync<T>(response, cancellation); }, ct);
}
