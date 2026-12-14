using SchoolGether.Domain.Coursework;
namespace SchoolGether.Application.Coursework;
public sealed partial class CourseworkService
{
    public async Task<CourseworkSubmission> GetAssessmentAsync(int id,int student,CancellationToken ct)
    {
        var s=await Scope("read",id,ct);Teacher(s);var t=await TaskFor(s,id,false,ct);
        if(!await students.StudentHasContextAsync(t.CourseId,t.ClassId,t.UnitId,t.AcademicYear,student,false,ct)) throw new CourseworkException("NotFound");
        var p=await store.FindSubmissionAsync(s,id,student,ct);return p?.SubmittedAt is not null ? p : throw new CourseworkException("NotFound");
    }
    public async Task<CourseworkTask> GetTaskAsync(int id,CancellationToken ct)
    { var s=await Scope("read",id,ct); return await TaskFor(s,id,false,ct); }
    public async Task<CourseworkTask> ConfigureScaleAsync(int id,long version,CourseworkScale? scale,CancellationToken ct)
    {
        var s=await Scope("scale",id,ct); Teacher(s);
        return await store.ExecuteAsync(s,async token=>{var t=await TaskFor(s,id,true,token);store.Bind(s,t);t.ConfigureScale(version,scale,clock.GetUtcNow().UtcDateTime);Append(s,t.ClientId.ToString("D"));return t;},ct);
    }
    public async Task<CourseworkSubmission> AssessAsync(int id,int student,long version,decimal? number,string? label,string? feedback,bool remove,CancellationToken ct)
    {
        var s=await Scope(remove ? "assessment-remove" : "assessment",id,ct); Teacher(s);
        return await store.ExecuteAsync(s,async token=>{
            var t=await TaskFor(s,id,true,token);
            if(!t.IsPublished) throw new CourseworkException("StateConflict");
            if(!await students.StudentHasContextAsync(t.CourseId,t.ClassId,t.UnitId,t.AcademicYear,student,true,token)) throw new CourseworkException("NotFound");
            var p=await store.FindSubmissionAsync(s,id,student,token) ?? throw new CourseworkException("NotFound");
            store.Bind(s,p);if(remove)p.RemoveAssessment(version,clock.GetUtcNow().UtcDateTime);else p.Assess(version,t.Scale,number,label,feedback,clock.GetUtcNow().UtcDateTime);
            Append(s,$"{id}:{student}");return p;
        },ct);
    }
}
