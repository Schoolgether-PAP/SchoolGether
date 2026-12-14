using System.Net;
using System.Net.Http.Json;
using System.Reflection;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.JSInterop;
using SchoolGether.ApiClient.Identity;
using SchoolGether.Contracts.Coursework;
using SchoolGether.Contracts.Identity;
using SchoolGether.Web.Coursework;
using SchoolGether.Web.Identity;
namespace SchoolGether.Web.Tests;
public sealed class CourseworkAssessmentEditorTests
{
    [Fact] public async Task Unsaved_assessment_is_dirty_but_does_not_claim_a_pending_send()
    {
        using var f=new Fixture();using var c=await f.Open();bool blocked=true,dirty=false;
        typeof(CourseworkAssessmentEditor).GetProperty("BlockingChanged")!.SetValue(c,EventCallback.Factory.Create<bool>(new object(),v=>blocked=v));
        typeof(CourseworkAssessmentEditor).GetProperty("DirtyChanged")!.SetValue(c,EventCallback.Factory.Create<bool>(new object(),v=>dirty=v));
        Set(c,"numberText","10");await Call(c,"Notify");Assert.False(blocked);Assert.True(dirty);
        await Call(c,"Cancel");Assert.False(blocked);Assert.False(dirty);
    }
    [Fact] public async Task Zero_is_saved_and_lost_acknowledgement_is_confirmed_before_retry()
    {
        using var f=new Fixture();using var c=await f.Open(); Set(c,"numberText","0");await Call(c,"Save");Assert.Equal(0m,f.Saved.AssessmentNumber);Assert.Null(Get<object?>(c,"pending"));
        Set(c,"numberText","12,5");f.Lose=true;await Call(c,"Save");Assert.Equal(12.5m,f.Saved.AssessmentNumber);Assert.NotNull(Get<object?>(c,"pending"));
        f.Lose=false;await Call(c,"Save");Assert.Null(Get<object?>(c,"pending"));Assert.Equal(2,f.Writes);
    }
    [Fact] public async Task Invalid_number_does_not_send_and_conflict_preserves_edited_text()
    {
        using var f=new Fixture();using var c=await f.Open();Set(c,"numberText","abc");await Call(c,"Save");Assert.Equal(0,f.Writes);
        Set(c,"numberText","10");f.Conflict=true;await Call(c,"Save");Assert.Equal("10",Get<string>(c,"numberText"));Assert.True(Get<bool>(c,"conflict"));
    }
    static void Set(object o,string n,object? v)=>o.GetType().GetField(n,BindingFlags.NonPublic|BindingFlags.Instance)!.SetValue(o,v);
    static T Get<T>(object o,string n)=>(T)o.GetType().GetField(n,BindingFlags.NonPublic|BindingFlags.Instance)!.GetValue(o)!;
    static async Task Call(object o,string n){var r=o.GetType().GetMethod(n,BindingFlags.NonPublic|BindingFlags.Instance)!.Invoke(o,null);if(r is Task t)await t;}
    sealed class Fixture:HttpMessageHandler
    {
        readonly ServiceProvider services;public bool Lose,Conflict;public int Writes;
        public CourseworkSubmissionResponse Saved=new(3,"Resposta",DateTime.UtcNow,false,null,2);
        public Fixture(){var s=new ServiceCollection();s.AddMemoryIdentitySession("https://example.test/",false);s.AddSingleton<IJSRuntime>(new Js());s.AddScoped(_=>new HttpClient(this,false){BaseAddress=new("https://example.test/")});services=s.BuildServiceProvider();}
        public async Task<CourseworkAssessmentEditor> Open()
        {
            await services.GetRequiredService<IdentitySession>().SignInAsync(new("user@example.test","test-password"));var c=new CourseworkAssessmentEditor();
            foreach(var p in c.GetType().GetProperties(BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance))if(p.GetCustomAttribute<InjectAttribute>() is not null)p.SetValue(c,services.GetRequiredService(p.PropertyType));
            typeof(CourseworkAssessmentEditor).GetProperty("Submission")!.SetValue(c,Saved);typeof(CourseworkAssessmentEditor).GetProperty("Scale")!.SetValue(c,new CourseworkScaleResponse("Numeric","Valores",0,20,1));
            await Call(c,"OnInitialized");await Call(c,"OnParametersSet");return c;
        }
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage r,CancellationToken ct)
        {
            var path=r.RequestUri!.AbsolutePath;var a=new AccountResponse(2,"user@example.test","Professor","Teacher",1);
            if(path.EndsWith("/login"))return Json(new TokenResponse("token",DateTime.UtcNow.AddHours(1),new string('a',64),DateTime.UtcNow.AddDays(1),a));if(path.EndsWith("/me"))return Json(a);
            if(r.Method==HttpMethod.Get)return Json(Saved);
            if(Conflict)return new(HttpStatusCode.Conflict);
            var q=(await r.Content!.ReadFromJsonAsync<CourseworkAssessmentRequest>(ct))!;Writes++;Saved=Saved with{RowVersion=Saved.RowVersion+1,AssessmentNumber=q.Number,AssessmentLabel=q.Label,Feedback=q.Feedback};if(Lose)throw new HttpRequestException("Lost acknowledgement");return Json(Saved);
        }
        static HttpResponseMessage Json<T>(T v)=>new(HttpStatusCode.OK){Content=JsonContent.Create(v)};
        protected override void Dispose(bool disposing){if(disposing)services.Dispose();base.Dispose(disposing);}
    }
    sealed class Js:IJSRuntime{public ValueTask<T> InvokeAsync<T>(string id,object?[]? args)=>ValueTask.FromResult((T)(object)true);public ValueTask<T> InvokeAsync<T>(string id,CancellationToken ct,object?[]? args)=>InvokeAsync<T>(id,args);}
}
