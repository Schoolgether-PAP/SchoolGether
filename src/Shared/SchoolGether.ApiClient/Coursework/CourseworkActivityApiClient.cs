using SchoolGether.Contracts.Coursework;

namespace SchoolGether.ApiClient.Coursework;

public sealed partial class CourseworkApiClient
{
    public Task<CourseworkActivityResponse> ActivityAsync(string year, CancellationToken ct = default) =>
        Send<CourseworkActivityResponse>(HttpMethod.Get, $"{Path}/activity?academicYear={Uri.EscapeDataString(year)}", null, ct);
}
