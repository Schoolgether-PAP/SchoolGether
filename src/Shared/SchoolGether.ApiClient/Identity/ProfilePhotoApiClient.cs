using System.Net;
using System.Net.Http.Headers;
using SchoolGether.Contracts.Identity;

namespace SchoolGether.ApiClient.Identity;

public sealed record ProfilePhotoData(byte[] Bytes, string ContentType);
public sealed class ProfilePhotoApiClient(HttpClient http, IdentitySession session)
{
    public const int MaximumBytes = 10 * 1024 * 1024;
    public Task<ProfilePhotoData?> GetAsync(CancellationToken ct = default) => session.ExecuteAuthorizedAsync(async (token, operationToken) =>
    {
        using var request = Request(HttpMethod.Get, token);
        using var response = await http.SendAsync(request, operationToken);
        if (response.StatusCode == HttpStatusCode.NotFound) return null;
        await ApiResponseReader.EnsureSuccessAsync(response, operationToken);
        var type = response.Content.Headers.ContentType?.MediaType;
        var bytes = await response.Content.ReadAsByteArrayAsync(operationToken);
        if (type is not ("image/png" or "image/jpeg" or "image/webp") || bytes.Length is 0 or > MaximumBytes)
            throw new HttpRequestException("InvalidPhotoResponse");
        return new ProfilePhotoData(bytes, type);
    }, ct);
    public Task PutAsync(byte[] bytes, CancellationToken ct = default) => PutAsync(bytes, new(), ct);
    public Task PutAsync(byte[] bytes, ProfilePhotoResize resize, CancellationToken ct = default) => session.ExecuteAuthorizedAsync(async (token, operationToken) =>
    {
        if (bytes.Length > MaximumBytes) throw new ArgumentException("PhotoTooLarge", nameof(bytes));
        using var request = Request(HttpMethod.Put, token);
        request.RequestUri = new Uri("api/v1/identity/photo?mode=" + Uri.EscapeDataString(resize.Mode) +
            FormattableString.Invariant($"&zoom={resize.Zoom}&x={resize.X}&y={resize.Y}"), UriKind.Relative);
        request.Content = new ByteArrayContent(bytes);
        request.Content.Headers.ContentType = new("application/octet-stream");
        using var response = await http.SendAsync(request, operationToken);
        await ApiResponseReader.EnsureSuccessAsync(response, operationToken); return true;
    }, ct);
    public Task DeleteAsync(CancellationToken ct = default) => session.ExecuteAuthorizedAsync(async (token, operationToken) =>
    {
        using var request = Request(HttpMethod.Delete, token);
        using var response = await http.SendAsync(request, operationToken);
        await ApiResponseReader.EnsureSuccessAsync(response, operationToken); return true;
    }, ct);
    private static HttpRequestMessage Request(HttpMethod method, string token) => new(method, "api/v1/identity/photo")
    { Headers = { Authorization = new AuthenticationHeaderValue("Bearer", token) } };
}
