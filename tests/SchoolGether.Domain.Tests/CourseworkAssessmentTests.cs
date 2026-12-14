using SchoolGether.Domain.Coursework;
namespace SchoolGether.Domain.Tests;
public sealed class CourseworkAssessmentTests
{
    static DateTime Now => DateTime.UtcNow;
    static CourseworkTask Task() => CourseworkTask.Create(1,2,Guid.NewGuid(),1,1,1,"2026/2027","Tarefa","Enunciado",Now.AddDays(1),"hash",Now);
    static CourseworkScale Numeric(int places=1) => CourseworkScale.Create("Numeric","Valores",0,20,places,null);
    [Fact] public void Scale_is_fixed_after_publication()
    { var t=Task(); t.ConfigureScale(1,Numeric(),Now); t.Publish(2,Now); Assert.Equal("Valores",t.Scale!.Name); Assert.Throws<CourseworkException>(()=>t.ConfigureScale(3,null,Now)); }
    [Theory] [InlineData(-1000001,20,1)] [InlineData(0,1000001,1)] [InlineData(20,0,1)] [InlineData(0,20,3)] [InlineData(0.1,20,0)]
    public void Invalid_numeric_scale_is_rejected(double min,double max,int places)
    { Assert.Throws<CourseworkException>(()=>CourseworkScale.Create("Numeric","Valores",(decimal)min,(decimal)max,places,null)); }
    [Fact] public void Qualitative_labels_are_distinct_and_bounded()
    { Assert.Throws<CourseworkException>(()=>CourseworkScale.Create("Qualitative","Menções",null,null,null,["Bom"," bom "])); Assert.Throws<CourseworkException>(()=>CourseworkScale.Create("Qualitative","Menções",null,null,null,["Bom"])); }
    [Fact] public void Assessment_requires_submission_and_preserves_zero_and_content()
    { var s=CourseworkSubmission.Create(1,1,3,"Texto",Now); Assert.Throws<CourseworkException>(()=>s.Assess(1,Numeric(),0,null,null,Now)); s.Submit(1,Guid.NewGuid(),Now.AddDays(1),Now); s.Assess(2,Numeric(),0,null,"Comentário",Now); Assert.Equal(0m,s.AssessmentNumber); Assert.Equal("Texto",s.Text); s.SetFeedback(3,"Cliente antigo",Now); Assert.Equal(0m,s.AssessmentNumber); }
    [Fact] public void Result_must_match_scale_without_rounding()
    { var s=CourseworkSubmission.Create(1,1,3,"Texto",Now); s.Submit(1,Guid.NewGuid(),Now.AddDays(1),Now); Assert.Throws<CourseworkException>(()=>s.Assess(2,Numeric(),10.12m,null,null,Now)); Assert.Throws<CourseworkException>(()=>s.Assess(2,Numeric(),21,null,null,Now)); Assert.Throws<CourseworkException>(()=>s.Assess(2,null,1,null,null,Now)); var q=CourseworkScale.Create("Qualitative","Menções",null,null,null,["Suficiente","Bom"]); s.Assess(2,q,null,"Bom",null,Now); Assert.Equal("Bom",s.AssessmentLabel); Assert.Throws<CourseworkException>(()=>s.RemoveAssessment(2,Now)); s.RemoveAssessment(3,Now); Assert.Null(s.AssessmentLabel); Assert.Null(s.Feedback); }
}
