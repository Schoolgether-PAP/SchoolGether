using System.Net;
using System.Text.Json;
using SchoolGether.ApiClient.Conversations;
using SchoolGether.ApiClient.Identity;
using SchoolGether.Contracts.Conversations;
namespace SchoolGether.ApiClient.Tests;
public sealed class ConversationsApiClientTests
{
    [Fact] public async Task Attachment_send_preserves_key_text_and_file_in_one_request()
    {
        using var f=new SessionTestFixture(); await f.Session.SignInAsync(SessionTestFixture.Credentials);
        var key=Guid.NewGuid();var api=new ConversationsApiClient(f.Http,f.Session);
        f.Respond=(_,_)=>Task.FromResult(SessionTestFixture.Json(new ConversationMessageResponse(8,2,key,"Documento",DateTime.UtcNow)));
        await api.SendFileAsync(4,key,"Documento","ficha.pdf",_=>Task.FromResult<Stream>(new MemoryStream("%PDF-one"u8.ToArray())));
        var request=Assert.Single(f.Requests,x=>x.Path.EndsWith("/4/messages/file"));
        Assert.Contains(key.ToString(),request.Body);Assert.Contains("Documento",request.Body);Assert.Contains("ficha.pdf",request.Body);Assert.Contains("%PDF-one",request.Body);
    }
    [Fact] public async Task Send_preserves_idempotency_key_and_search_is_escaped()
    {
        using var f = new SessionTestFixture(); await f.Session.SignInAsync(SessionTestFixture.Credentials);
        var key=Guid.NewGuid();var api=new ConversationsApiClient(f.Http,f.Session);
        f.Respond=(_,_)=>Task.FromResult(SessionTestFixture.Json(new ConversationMessageResponse(8,2,key,"olá",DateTime.UtcNow)));
        var message=await api.SendAsync(4,key,"olá");Assert.Equal(key,message.ClientId);
        var request=Assert.Single(f.Requests,x=>x.Method=="POST" && x.Path.EndsWith("/4/messages"));
        using var json=JsonDocument.Parse(request.Body!);Assert.Equal(key,json.RootElement.GetProperty("clientId").GetGuid());Assert.Equal("olá",json.RootElement.GetProperty("text").GetString());Assert.False(json.RootElement.TryGetProperty("institutionId",out _));
        f.Respond=(_,_)=>Task.FromResult(SessionTestFixture.Json(new ConversationPageResponse([],0,1,30)));
        await api.ListAsync("a&b",1,30);Assert.Contains(f.Requests,x=>x.Path.Contains("search=a%26b"));
        f.Respond=(_,_)=>Task.FromResult(SessionTestFixture.Json(Array.Empty<ConversationMessageResponse>()));
        await api.NewMessagesAsync(4,99,30);Assert.Contains(f.Requests,x=>x.Path.EndsWith("/4/messages?pageSize=30&afterId=99"));
        f.Respond=(_,_)=>Task.FromResult(SessionTestFixture.Json(new ConversationOperationStatusResponse("Confirmed")));
        Assert.Equal("Confirmed",(await api.OperationStatusAsync("send",key,8)).Status);
        Assert.Contains(f.Requests,x=>x.Path.EndsWith($"/operations/send/{key:D}?recipientId=8"));
        f.Respond=(_,_)=>Task.FromResult(new HttpResponseMessage(HttpStatusCode.Conflict));
        Assert.Equal(HttpStatusCode.Conflict,(await Assert.ThrowsAsync<IdentityApiException>(()=>api.SendAsync(4,key,"outro"))).StatusCode);
    }
}
