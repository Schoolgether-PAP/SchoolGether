using SchoolGether.Application.Academic;
using SchoolGether.Application.Conversations;
using SchoolGether.Domain.Conversations;

namespace SchoolGether.Api.IntegrationTests;

// Revoke precisely after the preliminary authorization has succeeded, before content SQL.
internal sealed class InterleavedConversationStore(IConversationStore inner,Func<Task> afterAuthorization,Func<ConversationScope,Task>? beforeCommit=null,Action<ConversationScope>? beforeFind=null):IConversationStore
{
    public bool WriteOutcomeUncertain => inner.WriteOutcomeUncertain;
    public Task<ConversationPage> ListAsync(ConversationScope s,IQueryable<ConversationRecipient> r,string search,int page,int size,CancellationToken ct)=>inner.ListAsync(s,r,search,page,size,ct);
    public Task<Conversation?> FindForSendAsync(ConversationScope s,int id,CancellationToken ct) {beforeFind?.Invoke(s);return inner.FindForSendAsync(s,id,ct);}
    public Task<Conversation?> FindPairAsync(ConversationScope s,int recipient,CancellationToken ct)=>inner.FindPairAsync(s,recipient,ct);
    public Task<ConversationOpenReceipt?> FindOpenKeyAsync(ConversationScope s,Guid key,CancellationToken ct)=>inner.FindOpenKeyAsync(s,key,ct);
    public Task<ConversationMessage?> FindMessageKeyAsync(ConversationScope s,Guid key,CancellationToken ct)=>inner.FindMessageKeyAsync(s,key,ct);
    public Task<IReadOnlyList<ConversationMessage>> MessagesAsync(ConversationScope s,IQueryable<ConversationRecipient> r,int id,int? before,int? after,int size,CancellationToken ct)=>inner.MessagesAsync(s,r,id,before,after,size,ct);
    public async Task<bool> AuthorizedAsync(ConversationScope s,IQueryable<ConversationRecipient> r,int id,CancellationToken ct) {var result=await inner.AuthorizedAsync(s,r,id,ct);if(result)await afterAuthorization();return result;}
    public void Add(ConversationScope s,Conversation c)=>inner.Add(s,c);
    public void Add(ConversationScope s,ConversationMessage m)=>inner.Add(s,m);
    public void Add(ConversationScope s,ConversationOpenReceipt r)=>inner.Add(s,r);
    public Task<T> ExecuteAsync<T>(ConversationScope s,Func<CancellationToken,Task<T>> action,CancellationToken ct)=>inner.ExecuteAsync(s,async token=>{var result=await action(token);if(beforeCommit is not null)await beforeCommit(s);return result;},ct);
}
