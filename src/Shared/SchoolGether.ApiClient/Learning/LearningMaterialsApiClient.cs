using System.Net.Http.Headers;
using System.Net.Http.Json;
using SchoolGether.ApiClient.Identity;
using SchoolGether.Contracts.Learning;
namespace SchoolGether.ApiClient.Learning;
public sealed class LearningMaterialsApiClient(HttpClient http, IdentitySession session)
{
    const string Path = "api/v1/learning/materials";
    public Task<LearningMaterialResponse> GetAsync(int id, CancellationToken ct = default) => Send<LearningMaterialResponse>(HttpMethod.Get, $"{Path}/{id}", null, ct);
    public Task<LearningMaterialPageResponse> ListAsync(string year, int page = 1, CancellationToken ct = default, bool allYears = false) => Send<LearningMaterialPageResponse>(HttpMethod.Get, $"{Path}?academicYear={Uri.EscapeDataString(year)}&page={page}{(allYears ? "&allYears=true" : "")}", null, ct);
    public Task<LearningMaterialPageResponse> SearchAsync(string year, int page, string? search, int? classId, int? unitId, bool? published, CancellationToken ct = default, bool allYears = false)
    {
        var path = $"{Path}?academicYear={Uri.EscapeDataString(year)}&page={page}";
        if (!string.IsNullOrWhiteSpace(search)) path += "&search=" + Uri.EscapeDataString(search.Trim());
        if (classId is not null) path += "&classId=" + classId;
        if (unitId is not null) path += "&unitId=" + unitId;
        if (published is not null) path += "&published=" + (published.Value ? "true" : "false");
        if (allYears) path += "&allYears=true";
        return Send<LearningMaterialPageResponse>(HttpMethod.Get, path, null, ct);
    }
    public Task<LearningMaterialResponse> CreateAsync(CreateLearningMaterialRequest body, CancellationToken ct = default) => Send<LearningMaterialResponse>(HttpMethod.Post, Path, body, ct);
    public Task<LearningMaterialResponse> UpdateAsync(int id, UpdateLearningMaterialRequest body, CancellationToken ct = default) => Send<LearningMaterialResponse>(HttpMethod.Put, $"{Path}/{id}", body, ct);
    public Task<LearningMaterialResponse> ArchiveAsync(int id, long version, CancellationToken ct = default) => Send<LearningMaterialResponse>(HttpMethod.Post, $"{Path}/{id}/archive", new LearningMaterialStateRequest(version), ct);
    public Task<LearningMaterialResponse> UploadAsync(int id, long version, Guid clientId, string name, Func<CancellationToken, Task<Stream>> open, CancellationToken ct = default)
    {
        if (clientId == Guid.Empty || string.IsNullOrWhiteSpace(name) || name.Length > 180 || name.Any(char.IsControl) || name.IndexOfAny(['/', '\\', ':', '\"']) >= 0) throw new ArgumentException("InvalidFile");
        return session.ExecuteAuthorizedAsync(async (token, cancellation) =>
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, $"{Path}/{id}/file");
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
            using var form = new MultipartFormDataContent();
            form.Add(new StringContent(clientId.ToString("D")), "clientId");
            form.Add(new StringContent(version.ToString(System.Globalization.CultureInfo.InvariantCulture)), "rowVersion");
            form.Add(new StreamContent(await open(cancellation)), "file", name);
            request.Content = form;
            using var response = await http.SendAsync(request, cancellation);
            return await ApiResponseReader.ReadAsync<LearningMaterialResponse>(response, cancellation);
        }, ct);
    }
    public Task<LearningMaterialDownload> DownloadAsync(int id, CancellationToken ct = default) => session.ExecuteAuthorizedAsync(async (token, cancellation) =>
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, $"{Path}/{id}/file");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        using var response = await http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellation);
        await ApiResponseReader.EnsureSuccessAsync(response, cancellation);
        await using var source = await response.Content.ReadAsStreamAsync(cancellation);
        using var target = new MemoryStream(); var buffer = new byte[81920]; int count;
        while ((count = await source.ReadAsync(buffer, cancellation)) != 0)
        {
            if (target.Length + count > 10 * 1024 * 1024) throw new IOException("FileTooLarge");
            await target.WriteAsync(buffer.AsMemory(0, count), cancellation);
        }
        return new LearningMaterialDownload(target.ToArray(), response.Content.Headers.ContentType?.MediaType ?? "application/octet-stream");
    }, ct);
    Task<T> Send<T>(HttpMethod method, string path, object? body, CancellationToken ct) => session.ExecuteAuthorizedAsync(async (token, cancellation) => { using var request = new HttpRequestMessage(method, path); request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token); if (body is not null) request.Content = JsonContent.Create(body); using var response = await http.SendAsync(request, cancellation); return await ApiResponseReader.ReadAsync<T>(response, cancellation); }, ct);
}
public sealed record LearningMaterialDownload(byte[] Content, string ContentType);
