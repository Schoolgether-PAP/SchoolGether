using System.Net.Http.Headers;
using System.Net.Http.Json;
using SchoolGether.ApiClient.Identity;
using SchoolGether.Contracts.Conversations;
namespace SchoolGether.ApiClient.Conversations;
public sealed class ConversationsApiClient(HttpClient http, IdentitySession session)
{
    public string PersistenceScope => http.BaseAddress?.AbsoluteUri ?? throw new InvalidOperationException("ApiOriginRequired");
    public Task<ConversationMessageResponse> SendFileAsync(int id, Guid clientId, string text, string name, Func<CancellationToken,Task<Stream>> open, CancellationToken ct=default)
    {
        if(clientId==Guid.Empty || string.IsNullOrWhiteSpace(name) || name.Length>180 || name.Any(char.IsControl) || name.IndexOfAny(['/', '\\', ':', '"'])>=0)throw new ArgumentException("InvalidFile");
        return session.ExecuteAuthorizedAsync(async (token,cancellation)=>{
            using var request=new HttpRequestMessage(HttpMethod.Post,$"api/v1/conversations/{id}/messages/file");
            request.Headers.Authorization=new AuthenticationHeaderValue("Bearer",token);
            using var form=new MultipartFormDataContent();
            form.Add(new StringContent(clientId.ToString("D")),"clientId");form.Add(new StringContent(text),"text");
            form.Add(new StreamContent(await open(cancellation)),"file",name);request.Content=form;
            using var response=await http.SendAsync(request,cancellation);
            return await ApiResponseReader.ReadAsync<ConversationMessageResponse>(response,cancellation);
        },ct);
    }
    public Task<ConversationDownload> DownloadFileAsync(int id,int messageId,CancellationToken ct=default)=>session.ExecuteAuthorizedAsync(async(token,cancellation)=>{
        using var request=new HttpRequestMessage(HttpMethod.Get,$"api/v1/conversations/{id}/messages/{messageId}/file");
        request.Headers.Authorization=new AuthenticationHeaderValue("Bearer",token);
        using var response=await http.SendAsync(request,HttpCompletionOption.ResponseHeadersRead,cancellation);
        await ApiResponseReader.EnsureSuccessAsync(response,cancellation);
        await using var source=await response.Content.ReadAsStreamAsync(cancellation);using var target=new MemoryStream();var buffer=new byte[81920];int count;
        while((count=await source.ReadAsync(buffer,cancellation))!=0){if(target.Length+count>10*1024*1024)throw new IOException("FileTooLarge");await target.WriteAsync(buffer.AsMemory(0,count),cancellation);}
        return new ConversationDownload(target.ToArray(),response.Content.Headers.ContentType?.MediaType??"application/octet-stream");
    },ct);
    public Task<ConversationOperationStatusResponse> OperationStatusAsync(string kind, Guid key, int recipientId, CancellationToken ct=default) => Send<ConversationOperationStatusResponse>(HttpMethod.Get,$"api/v1/conversations/operations/{Uri.EscapeDataString(kind)}/{key:D}?recipientId={recipientId}",null,ct);
    Task<T> Send<T>(HttpMethod method, string path, object? body, CancellationToken ct) => session.ExecuteAuthorizedAsync(async (token, cancellation) => { using var request = new HttpRequestMessage(method,path); request.Headers.Authorization = new AuthenticationHeaderValue("Bearer",token); if (body is not null) request.Content = JsonContent.Create(body); using var response = await http.SendAsync(request,cancellation); return await ApiResponseReader.ReadAsync<T>(response,cancellation); },ct);
    public Task<ConversationPageResponse> ListAsync(string? search, int page, int size, CancellationToken ct = default) => Send<ConversationPageResponse>(HttpMethod.Get,$"api/v1/conversations?search={Uri.EscapeDataString(search ?? "")}&page={page}&pageSize={size}",null,ct);
    public Task<RecipientPageResponse> RecipientsAsync(string? search, int page, int size, CancellationToken ct = default) => Send<RecipientPageResponse>(HttpMethod.Get,$"api/v1/conversations/recipients?search={Uri.EscapeDataString(search ?? "")}&page={page}&pageSize={size}",null,ct);
    public Task<OpenConversationResponse> OpenAsync(int recipientId, Guid clientId, CancellationToken ct = default) => Send<OpenConversationResponse>(HttpMethod.Post,"api/v1/conversations",new OpenConversationRequest(recipientId,clientId),ct);
    public Task<ConversationMessageResponse[]> MessagesAsync(int id, int? beforeId, int size, CancellationToken ct = default) => Send<ConversationMessageResponse[]>(HttpMethod.Get,$"api/v1/conversations/{id}/messages?pageSize={size}" + (beforeId.HasValue ? $"&beforeId={beforeId}" : ""),null,ct);
    public Task<ConversationMessageResponse[]> NewMessagesAsync(int id, int afterId, int size, CancellationToken ct = default) => Send<ConversationMessageResponse[]>(HttpMethod.Get,$"api/v1/conversations/{id}/messages?pageSize={size}&afterId={afterId}",null,ct);
    public Task<ConversationMessageResponse> SendAsync(int id, Guid clientId, string text, CancellationToken ct = default) => Send<ConversationMessageResponse>(HttpMethod.Post,$"api/v1/conversations/{id}/messages",new SendConversationMessageRequest(clientId,text),ct);
}
public sealed record ConversationDownload(byte[] Content,string ContentType);
