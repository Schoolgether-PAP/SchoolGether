using System.Text.Json;
namespace SchoolGether.Domain.Coursework;

public sealed record CourseworkScale(string Kind,string Name,decimal? Minimum,decimal? Maximum,int? DecimalPlaces,string[]? Labels)
{
    public static CourseworkScale Create(string kind,string name,decimal? minimum,decimal? maximum,int? places,IReadOnlyList<string>? labels)
    {
        name=name?.Trim() ?? "";
        if(name.Length is <1 or >80) throw new CourseworkException("InvalidScale");
        if(kind=="Numeric")
        {
            if(minimum is null || maximum is null || places is null or <0 or >2 || minimum < -1000000 || maximum > 1000000 || minimum>=maximum || labels is { Count:>0 } || decimal.Round(minimum.Value,places.Value)!=minimum || decimal.Round(maximum.Value,places.Value)!=maximum) throw new CourseworkException("InvalidScale");
            return new(kind,name,minimum,maximum,places,null);
        }
        if(kind!="Qualitative" || minimum is not null || maximum is not null || places is not null || labels is null || labels.Count is <2 or >20) throw new CourseworkException("InvalidScale");
        var clean=labels.Select(x=>x?.Trim() ?? "").ToArray();
        if(clean.Any(x=>x.Length is <1 or >80) || clean.Distinct(StringComparer.OrdinalIgnoreCase).Count()!=clean.Length) throw new CourseworkException("InvalidScale");
        return new(kind,name,null,null,null,clean);
    }
    public void ValidateResult(decimal? number,string? label)
    {
        if(number is null && label is null) return;
        if(Kind=="Numeric" && (number is null || label is not null || number<Minimum || number>Maximum || decimal.Round(number.Value,DecimalPlaces!.Value)!=number)) throw new CourseworkException("InvalidAssessment");
        if(Kind=="Qualitative" && (number is not null || label is null || !Labels!.Contains(label,StringComparer.Ordinal))) throw new CourseworkException("InvalidAssessment");
    }
}
public sealed partial class CourseworkTask
{
    public string? AssessmentScaleJson { get; private set; }
    public CourseworkScale? Scale => AssessmentScaleJson is null ? null : JsonSerializer.Deserialize<CourseworkScale>(AssessmentScaleJson);
    public void ConfigureScale(long version,CourseworkScale? scale,DateTime now)
    {
        Check(version); if(IsPublished) throw new CourseworkException("StateConflict");
        var validated=scale is null ? null : CourseworkScale.Create(scale.Kind,scale.Name,scale.Minimum,scale.Maximum,scale.DecimalPlaces,scale.Labels);
        AssessmentScaleJson=validated is null ? null : JsonSerializer.Serialize(validated); Touch(now);
    }
}
public sealed partial class CourseworkSubmission
{
    public decimal? AssessmentNumber { get; private set; }
    public string? AssessmentLabel { get; private set; }
    public void Assess(long version,CourseworkScale? scale,decimal? number,string? label,string? feedback,DateTime now)
    {
        Check(version); if(SubmittedAt is null) throw new CourseworkException("StateConflict");
        label=string.IsNullOrWhiteSpace(label) ? null : label.Trim(); feedback=string.IsNullOrWhiteSpace(feedback) ? null : feedback.Trim();
        if(feedback?.Length>8000 || number is null && label is null && feedback is null || scale is null && (number is not null || label is not null)) throw new CourseworkException("InvalidAssessment");
        scale?.ValidateResult(number,label); AssessmentNumber=number; AssessmentLabel=label; Feedback=feedback; Touch(now);
    }
    public void RemoveAssessment(long version,DateTime now)
    { Check(version); if(SubmittedAt is null) throw new CourseworkException("StateConflict"); AssessmentNumber=null;AssessmentLabel=null;Feedback=null;Touch(now); }
}
