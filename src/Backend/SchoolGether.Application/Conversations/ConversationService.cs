using SchoolGether.Application.Academic;
using SchoolGether.Application.Audit;
using SchoolGether.Application.Identity;
using SchoolGether.Domain.Conversations;
namespace SchoolGether.Application.Conversations;
public sealed record ConversationListItem(int Id, int RecipientId, string RecipientName, DateTime CreatedAt);
public sealed record ConversationPage(IReadOnlyList<ConversationListItem> Items, int Total);
public sealed class ConversationScope(int actor, string name, int tenant, string operation)
{
    public int ActorId { get; } = actor; public string ActorName { get; } = name; public int InstitutionId { get; } = tenant; public string Operation { get; } = operation;
}
public interface IConversationStore
{
    bool WriteOutcomeUncertain { get; }
    Task<ConversationPage> ListAsync(ConversationScope scope, IQueryable<ConversationRecipient> recipients, string search, int page, int size, CancellationToken ct);
    Task<Conversation?> FindForSendAsync(ConversationScope scope, int id, CancellationToken ct);
    Task<Conversation?> FindPairAsync(ConversationScope scope, int recipient, CancellationToken ct);
    Task<ConversationOpenReceipt?> FindOpenKeyAsync(ConversationScope scope, Guid key, CancellationToken ct);
    Task<ConversationMessage?> FindMessageKeyAsync(ConversationScope scope, Guid key, CancellationToken ct);
    Task<IReadOnlyList<ConversationMessage>> MessagesAsync(ConversationScope scope, IQueryable<ConversationRecipient> recipients, int id, int? before, int? after, int size, CancellationToken ct);
    Task<bool> AuthorizedAsync(ConversationScope scope, IQueryable<ConversationRecipient> recipients, int id, CancellationToken ct);
    void Add(ConversationScope scope, Conversation conversation); void Add(ConversationScope scope, ConversationMessage message); void Add(ConversationScope scope, ConversationOpenReceipt receipt);
    Task<T> ExecuteAsync<T>(ConversationScope scope, Func<CancellationToken, Task<T>> action, CancellationToken ct);
}
public sealed partial class ConversationService(ICurrentAccount current, IIdentityStore identities, IConversationDirectory directory, IConversationStore store, IAuditWriter audit, TimeProvider clock, IConversationFileStore? files = null, SchoolGether.Application.Learning.ILearningFileStorage? storage = null)
{
    async Task<ConversationScope> Scope(string operation, CancellationToken ct)
    {
        var account = current.UserId is int actor ? await identities.FindForAuthenticationAsync(actor, ct) : null;
        if (account is null || account.InstitutionId != current.InstitutionId || account.Role.ToString() != current.Role) throw new ConversationException("InvalidSession");
        if (current.Role is not ("Teacher" or "Student") || account.InstitutionId is not int tenant) throw new ConversationException("Forbidden");
        return new(account.Id, account.Name, tenant, operation);
    }
    static void CheckPage(int page, int size) { if (page < 1 || size is < 1 or > 100 || (long)(page - 1) * size > int.MaxValue) throw new ConversationException("InvalidInput"); }
    static string Search(string? value) { value = value?.Trim() ?? ""; if (value.Length > 200) throw new ConversationException("InvalidInput"); return value; }
    static int Other(Conversation c, int actor) => c.FirstUserId == actor ? c.SecondUserId : c.FirstUserId;
    public async Task<string> OperationStatusAsync(string kind,Guid key,int recipient,CancellationToken ct)
    {
        var s=await Scope("resolve",ct);
        if(kind is not ("open" or "send") || key==Guid.Empty || recipient<=0 || recipient==s.ActorId)throw new ConversationException("InvalidInput");
        return await store.ExecuteAsync(s,async token=>
        {
            // Only positive receipts settle an uncertain outcome. Absence cannot prove
            // that an older HTTP request will never arrive, even after link revocation.
            await directory.LockForWriteAsync(recipient,token);
            var confirmed=kind=="open" ? await store.FindOpenKeyAsync(s,key,token) is not null : await store.FindMessageKeyAsync(s,key,token) is not null;
            return confirmed ? "Confirmed" : "Unknown";
        },ct);
    }
    public async Task<(IReadOnlyList<ConversationRecipient> Items, int Total)> RecipientsAsync(string? search, int page, int size, CancellationToken ct)
    { await Scope("read", ct); CheckPage(page, size); return await directory.PageAsync(Search(search),page,size,ct); }
    public async Task<ConversationPage> ListAsync(string? search, int page, int size, CancellationToken ct)
    {
        var s = await Scope("read", ct); CheckPage(page, size);
        return await store.ListAsync(s, await directory.QueryAsync(ct), Search(search), page, size, ct);
    }
    public async Task<Conversation> OpenAsync(int recipient, Guid key, CancellationToken ct)
    {
        var s = await Scope("open", ct); var candidate = Conversation.Create(s.InstitutionId, s.ActorId, recipient, key, clock.GetUtcNow().UtcDateTime);
        return await store.ExecuteAsync(s, async token => {
            if (!await directory.LockForWriteAsync(recipient, token)) throw new ConversationException("NotFound");
            var existingKey = await store.FindOpenKeyAsync(s, key, token);
            if (existingKey is not null && existingKey.RecipientId != recipient) throw new ConversationException("VersionConflict");
            var existing = await store.FindPairAsync(s, recipient, token);
            if (existingKey is not null) return existing ?? throw new ConversationException("NotFound");
            var result = existing ?? candidate;
            if (existing is null) store.Add(s, candidate);
            store.Add(s, ConversationOpenReceipt.Create(s.InstitutionId, s.ActorId, recipient, key, result));
            audit.Append(new(new(s.ActorId, s.ActorName), "conversation.open", "conversation:" + key.ToString("D"), "success", "Confirmed", s.InstitutionId)); return result;
        }, ct);
    }
    public async Task<IReadOnlyList<ConversationMessage>> MessagesAsync(int id, int? before, int? after, int size, CancellationToken ct)
    {
        var s = await Scope("read", ct); if (id <= 0 || before <= 0 || after <= 0 || (before.HasValue && after.HasValue) || size is < 1 or > 100) throw new ConversationException("InvalidInput");
        var allowed = await directory.QueryAsync(ct);
        if (!await store.AuthorizedAsync(s, allowed, id, ct)) throw new ConversationException("NotFound");
        return await store.MessagesAsync(s, allowed, id, before, after, size, ct);
    }
    public async Task<ConversationMessage> SendAsync(int id, Guid key, string text, CancellationToken ct)
    {
        var s = await Scope("send", ct); var candidate = ConversationMessage.Create(s.InstitutionId, id, s.ActorId, key, text, clock.GetUtcNow().UtcDateTime);
        return await store.ExecuteAsync(s, async token => {
            var c = await store.FindForSendAsync(s, id, token) ?? throw new ConversationException("NotFound");
            if (!await directory.LockForWriteAsync(Other(c, s.ActorId), token)) throw new ConversationException("NotFound");
            var previous = await store.FindMessageKeyAsync(s, key, token);
            if (previous is not null) { if (previous.ConversationId != id || previous.Text != candidate.Text || previous.FileKey is not null) throw new ConversationException("VersionConflict"); return previous; }
            store.Add(s, candidate); audit.Append(new(new(s.ActorId, s.ActorName), "conversation.send", "conversation.message:" + key.ToString("D"), "success", "Confirmed", s.InstitutionId)); return candidate;
        }, ct);
    }
}
