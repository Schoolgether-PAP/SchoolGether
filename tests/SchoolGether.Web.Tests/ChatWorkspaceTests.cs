using System.Net;
using System.Net.Http.Json;
using System.Reflection;
using System.Text.Json;
using Microsoft.AspNetCore.Components.Routing;
using Microsoft.JSInterop;
using SchoolGether.ApiClient.Conversations;
using SchoolGether.ApiClient.Identity;
using SchoolGether.Contracts.Conversations;
using SchoolGether.Contracts.Identity;
using SchoolGether.Web.Conversations;
using SchoolGether.Web.Identity;
using SchoolGether.Web.Learning;

namespace SchoolGether.Web.Tests;

public sealed class ChatWorkspaceTests
{
    [Theory] [InlineData(false)] [InlineData(true)]
    public async Task Internal_navigation_respects_the_draft_discard_choice(bool discard)
    {
        using var f = new Fixture(); using var c = await f.Open();
        Set(c,"draft","Mensagem em edição"); f.Js.ConfirmResult=discard;
        var context = new LocationChangingContext { TargetLocation="https://example.test/tasks", HistoryEntryState=null, IsNavigationIntercepted=false, CancellationToken=CancellationToken.None };

        await Call(c,"BeforeNavigation",context);

        Assert.Equal(!discard,NavigationPrevented(context));
        Assert.Equal(1,f.Js.Confirmations);
        if(!discard) Assert.Equal("Mensagem em edição",Get<string>(c,"draft"));
    }
    [Theory] [InlineData("busy")] [InlineData("pending")] [InlineData("pendingOpen")]
    public async Task Internal_navigation_blocks_unresolved_work_without_a_discard_choice(string state)
    {
        using var f = new Fixture(); using var c = await f.Open();
        Set(c,"draft","Mensagem em edição");
        if(state=="busy") Set(c,state,true);
        else if(state=="pending") Set(c,state,(Guid.NewGuid(),"Mensagem em edição",4));
        else Set(c,state,(Guid.NewGuid(),new RecipientResponse(8,"Docente")));
        var context = new LocationChangingContext { TargetLocation="https://example.test/tasks", HistoryEntryState=null, IsNavigationIntercepted=false, CancellationToken=CancellationToken.None };

        await Call(c,"BeforeNavigation",context);

        Assert.True(NavigationPrevented(context));
        Assert.Equal(0,f.Js.Confirmations);
    }
    [Fact] public async Task Selecting_the_current_conversation_preserves_the_unsent_draft()
    {
        using var f = new Fixture(); var c = await f.Open();
        Set(c,"selected",Fixture.Conversation); Set(c,"draft","Mensagem em edição");
        await Call(c,"Select",Fixture.Conversation);
        Assert.Equal("Mensagem em edição",Get<string>(c,"draft")); c.Dispose();
    }
    [Fact] public async Task Polling_catches_up_more_than_one_page_without_history_gaps()
    {
        using var f = new Fixture(); var c = await f.Open();
        Set(c,"selected",Fixture.Conversation); Set(c,"messages",new[]{Fixture.Message(1)});
        f.Messages = Enumerable.Range(1,76).Select(Fixture.Message).ToArray();
        await Call(c,"Refresh");
        Assert.Equal(Enumerable.Range(1,76),Get<ConversationMessageResponse[]>(c,"messages").Select(x=>x.Id)); c.Dispose();
    }
    [Theory] [InlineData(400)] [InlineData(403)] [InlineData(404)] [InlineData(409)]
    public async Task A_first_definitive_send_rejection_restores_an_editable_draft(int status)
    {
        using var f = new Fixture(); var c = await f.Open();
        Set(c,"selected",Fixture.Conversation); Set(c,"draft","Conservar texto"); f.WriteStatus=(HttpStatusCode)status;
        await Call(c,"Send");
        Assert.Null(Get<object?>(c,"pending")); Assert.Equal("Conservar texto",Get<string>(c,"draft"));
        Assert.True(await c.ConfirmLeaveAsync()); c.Dispose();
    }
    [Fact] public async Task A_first_definitive_open_rejection_allows_recovery()
    {
        using var f = new Fixture(); var c = await f.Open(); f.WriteStatus=HttpStatusCode.NotFound;
        await Call(c,"Open",new RecipientResponse(8,"Docente"));
        Assert.Null(Get<object?>(c,"pendingOpen")); Assert.True(await c.ConfirmLeaveAsync()); c.Dispose();
    }
    [Fact] public async Task Uncertain_send_survives_reload_and_access_denial_with_the_same_key()
    {
        using var f = new Fixture(); var c = await f.Open(); Set(c,"selected",Fixture.Conversation); Set(c,"draft","Texto original");
        f.LoseWrite=true; await Call(c,"Send"); var request=Assert.Single(f.Writes); c.Dispose();
        c=await f.Open(); f.DenyRead=true; await Call(c,"Refresh");
        Assert.NotNull(Get<object?>(c,"pending")); Assert.Empty(Get<ConversationMessageResponse[]>(c,"messages"));
        Assert.False(await c.ConfirmLeaveAsync()); f.LoseWrite=false; f.WriteStatus=HttpStatusCode.NotFound;
        f.Resolution="Unknown"; await Call(c,"Send"); Assert.NotNull(Get<object?>(c,"pending"));
        f.Resolution="Confirmed"; await Call(c,"Send"); Assert.Null(Get<object?>(c,"pending")); Assert.Equal("",Get<string>(c,"draft"));
        Assert.All(f.Writes,x=>Assert.Equal(request,x)); c.Dispose();
        c=await f.Open(); Assert.Null(Get<object?>(c,"pending")); c.Dispose();
    }
    [Fact] public async Task Reloaded_operations_are_scoped_to_the_active_account()
    {
        using var f = new Fixture(); var c = await f.Open(); Set(c,"selected",Fixture.Conversation); Set(c,"draft","Privado");
        f.LoseWrite=true; await Call(c,"Send"); c.Dispose();
        f.AccountId=99; await f.SignIn(); c=await f.Open(); Assert.Null(Get<object?>(c,"pending")); c.Dispose();
        f.AccountId=7; await f.SignIn(); c=await f.Open(); Assert.NotNull(Get<object?>(c,"pending")); c.Dispose();
    }
    [Fact] public async Task Uncertain_open_survives_reload_and_definitive_retry_rejection_until_confirmed()
    {
        using var f=new Fixture();var c=await f.Open();f.LoseWrite=true;
        await Call(c,"Open",new RecipientResponse(8,"Docente"));var original=Assert.Single(f.Writes);c.Dispose();
        c=await f.Open();Assert.NotNull(Get<object?>(c,"pendingOpen"));
        f.LoseWrite=false;f.WriteStatus=HttpStatusCode.NotFound;await Call(c,"RetryOpen");
        Assert.NotNull(Get<object?>(c,"pendingOpen"));Assert.False(await c.ConfirmLeaveAsync());
        f.Resolution="Confirmed";await Call(c,"RetryOpen");Assert.Null(Get<object?>(c,"pendingOpen"));
        Assert.True(await c.ConfirmLeaveAsync());Assert.All(f.Writes,x=>Assert.Equal(original,x));c.Dispose();
    }
    [Fact] public async Task Late_recipient_search_does_not_replace_the_newer_result()
    {
        using var f = new Fixture(); var c=await f.Open();
        var old=new TaskCompletionSource<HttpResponseMessage>(TaskCreationOptions.RunContinuationsAsynchronously);
        f.OldSearch=old; Set(c,"recipientSearch","old"); var first=Call(c,"FindRecipients");
        Set(c,"recipientSearch","new"); await Call(c,"FindRecipients");
        old.SetResult(Fixture.Json(new RecipientPageResponse([new(1,"Old")],1,1,30))); await first;
        Assert.Equal("New",Assert.Single(Get<RecipientResponse[]>(c,"recipients")).Name); c.Dispose();
    }
    static bool NavigationPrevented(LocationChangingContext context)=>(bool)typeof(LocationChangingContext).GetProperty("DidPreventNavigation",BindingFlags.Instance|BindingFlags.NonPublic)!.GetValue(context)!;
    static T Get<T>(object target,string field)=>(T)target.GetType().GetField(field,BindingFlags.Instance|BindingFlags.NonPublic)!.GetValue(target)!;
    static void Set(object target,string field,object value)=>target.GetType().GetField(field,BindingFlags.Instance|BindingFlags.NonPublic)!.SetValue(target,value);
    static async Task Call(object target,string method,params object[] args) { if(target.GetType().GetMethod(method,BindingFlags.Instance|BindingFlags.NonPublic)!.Invoke(target,args) is Task task) await task; }
    sealed class Fixture : HttpMessageHandler
    {
        public static readonly ConversationResponse Conversation=new(4,8,"Docente",DateTime.UtcNow);
        public static ConversationMessageResponse Message(int id)=>new(id,8,Guid.NewGuid(),"Mensagem "+id,DateTime.UtcNow);
        public ConversationMessageResponse[] Messages=[]; public bool LoseWrite,DenyRead; public HttpStatusCode WriteStatus=HttpStatusCode.OK;
        public string Resolution="Unknown"; public int AccountId=7; public List<string> Writes=[];
        public TaskCompletionSource<HttpResponseMessage>? OldSearch;
        public JournalJs Js => js;
        readonly HttpClient http; readonly IdentitySession session; readonly JournalJs js=new(); readonly AccountChangeGuard guard;
        public Fixture() { http=new(this,false){BaseAddress=new("https://example.test/")}; session=new(new(http),new MemoryRefreshTokenStore(),TimeProvider.System); guard=new(js,new PendingLearningCreation<SchoolGether.Contracts.Learning.CreateLessonPlanRequest>(session),new PendingLearningCreation<SchoolGether.Contracts.Learning.CreateLearningMaterialRequest>(session)); }
        public Task SignIn()=>session.SignInAsync(new("teacher@example.test","test-password"));
        public async Task<ChatWorkspace> Open() { if(session.Account is null) await SignIn(); var c=new ChatWorkspace(); foreach(var p in typeof(ChatWorkspace).GetProperties(BindingFlags.Instance|BindingFlags.NonPublic)) { object? value=p.Name switch {"Api"=>new ConversationsApiClient(http,session),"Session"=>session,"JS"=>js,"Guard"=>guard,_=>null}; if(value is not null)p.SetValue(c,value); } await Call(c,"OnInitializedAsync"); return c; }
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,CancellationToken ct)
        {
            var path=request.RequestUri!.PathAndQuery; var account=new AccountResponse(AccountId,"teacher@example.test","Docente","Teacher",2);
            if(path.EndsWith("/login"))return Json(new TokenResponse("token",DateTime.UtcNow.AddHours(1),new string('a',64),DateTime.UtcNow.AddDays(1),account));
            if(path.EndsWith("/me"))return Json(account);
            if(request.Method==HttpMethod.Post) { Writes.Add(await request.Content!.ReadAsStringAsync(ct)); if(LoseWrite)throw new HttpRequestException("Lost response"); if(WriteStatus!=HttpStatusCode.OK)return new(WriteStatus); return path.EndsWith("/messages")?Json(Message(100)):Json(new OpenConversationResponse(4)); }
            if(path.Contains("/operations/"))return Json(new {Status=Resolution});
            if(path.Contains("/recipients")) { if(path.Contains("search=old") && OldSearch is not null)return await OldSearch.Task; return Json(new RecipientPageResponse([new(2,"New")],1,1,30)); }
            if(path.Contains("/messages")) { if(DenyRead)return new(HttpStatusCode.NotFound); var query=System.Web.HttpUtility.ParseQueryString(request.RequestUri.Query); var after=int.TryParse(query["afterId"],out var a)?a:(int?)null; var size=int.Parse(query["pageSize"]!); return Json(after.HasValue?Messages.Where(x=>x.Id>after).Take(size).ToArray():Messages.TakeLast(size).ToArray()); }
            return Json(new ConversationPageResponse([],0,1,30));
        }
        public static HttpResponseMessage Json<T>(T body)=>new(HttpStatusCode.OK){Content=JsonContent.Create(body)};
        protected override void Dispose(bool disposing) { if(disposing)http.Dispose();base.Dispose(disposing); }
    }
    sealed class JournalJs : IJSRuntime,IJSObjectReference
    {
        public bool ConfirmResult=true; public int Confirmations;
        readonly Dictionary<string,string> data=[];
        public ValueTask<T> InvokeAsync<T>(string id,object?[]? args)=>InvokeAsync<T>(id,CancellationToken.None,args);
        public ValueTask<T> InvokeAsync<T>(string id,CancellationToken ct,object?[]? args) {
            if(id=="confirm")Confirmations++;
            object? result=id switch {"import"=>this,"confirm"=>ConfirmResult,"isVisible"=>false,"loadPending"=>data.GetValueOrDefault((string)args![0]!),_=>null};
            if(id=="savePending")data[(string)args![0]!]=(string)args[1]!;
            if(id=="clearPending")data.Remove((string)args![0]!);
            return new(result is null?default!:(T)result);
        }
        public ValueTask DisposeAsync()=>ValueTask.CompletedTask;
    }
}
