using SchoolGether.Contracts.Coursework;
namespace SchoolGether.ApiClient.Coursework;
public sealed partial class CourseworkApiClient
{
    public Task<CourseworkResponse> GetAsync(int id,CancellationToken ct=default)=>Send<CourseworkResponse>(HttpMethod.Get,$"{Path}/{id}",null,ct);
    public Task<CourseworkResponse> ConfigureScaleAsync(int id,CourseworkScaleRequest r,CancellationToken ct=default)=>Send<CourseworkResponse>(HttpMethod.Put,$"{Path}/{id}/assessment-scale",r,ct);
    public Task<CourseworkSubmissionResponse> GetAssessmentAsync(int id,int student,CancellationToken ct=default)=>Send<CourseworkSubmissionResponse>(HttpMethod.Get,$"{Path}/{id}/submissions/{student}/assessment",null,ct);
    public Task<CourseworkSubmissionResponse> AssessAsync(int id,int student,CourseworkAssessmentRequest r,CancellationToken ct=default)=>Send<CourseworkSubmissionResponse>(HttpMethod.Put,$"{Path}/{id}/submissions/{student}/assessment",r,ct);
    public Task<CourseworkSubmissionResponse> RemoveAssessmentAsync(int id,int student,long version,CancellationToken ct=default)=>Send<CourseworkSubmissionResponse>(HttpMethod.Post,$"{Path}/{id}/submissions/{student}/assessment/remove",new CourseworkVersionRequest(version),ct);
}
