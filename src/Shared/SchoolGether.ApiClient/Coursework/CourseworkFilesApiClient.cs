using System.Net.Http.Headers;
using SchoolGether.ApiClient.Identity;
using SchoolGether.ApiClient.Learning;
using SchoolGether.Contracts.Coursework;

namespace SchoolGether.ApiClient.Coursework;
public sealed partial class CourseworkApiClient
{
    public Task<CourseworkResponse> UploadTaskFileAsync(int id, long version, Guid key, string name, Func<CancellationToken, Task<Stream>> open, CancellationToken ct = default) => UploadFile<CourseworkResponse>($"{Path}/{id}/file", version, key, name, open, ct);
    public Task<CourseworkSubmissionResponse> UploadSubmissionFileAsync(int id, long version, Guid key, string name, Func<CancellationToken, Task<Stream>> open, CancellationToken ct = default) => UploadFile<CourseworkSubmissionResponse>($"{Path}/{id}/submission/file", version, key, name, open, ct);
    Task<T> UploadFile<T>(string path, long version, Guid key, string name, Func<CancellationToken, Task<Stream>> open, CancellationToken ct)
    {
        if (key == Guid.Empty || string.IsNullOrWhiteSpace(name) || name.Length > 180 || name.Any(char.IsControl) || name.IndexOfAny(['/', '\\', ':', '\"']) >= 0) throw new ArgumentException("InvalidFile");
        return session.ExecuteAuthorizedAsync(async (token, cancellation) =>
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, path);
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
            using var form = new MultipartFormDataContent();
            form.Add(new StringContent(key.ToString("D")), "clientId"); form.Add(new StringContent(version.ToString(System.Globalization.CultureInfo.InvariantCulture)), "rowVersion");
            form.Add(new StreamContent(await open(cancellation)), "file", name); request.Content = form;
            using var response = await http.SendAsync(request, cancellation);
            return await ApiResponseReader.ReadAsync<T>(response, cancellation);
        }, ct);
    }
    public Task<LearningMaterialDownload> DownloadFileAsync(int id, bool submission = false, int? studentId = null, CancellationToken ct = default) => session.ExecuteAuthorizedAsync(async (token, cancellation) =>
    {
        var path = !submission ? $"{Path}/{id}/file" : studentId is int student ? $"{Path}/{id}/submissions/{student}/file" : $"{Path}/{id}/submission/file";
        using var request = new HttpRequestMessage(HttpMethod.Get, path); request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        using var response = await http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellation);
        await ApiResponseReader.EnsureSuccessAsync(response, cancellation);
        await using var source = await response.Content.ReadAsStreamAsync(cancellation);
        using var target = new MemoryStream(); var buffer = new byte[81920]; int count;
        while ((count = await source.ReadAsync(buffer, cancellation)) != 0)
        { if (target.Length + count > 10 * 1024 * 1024) throw new IOException("FileTooLarge"); await target.WriteAsync(buffer.AsMemory(0, count), cancellation); }
        return new LearningMaterialDownload(target.ToArray(), response.Content.Headers.ContentType?.MediaType ?? "application/octet-stream");
    }, ct);
}
