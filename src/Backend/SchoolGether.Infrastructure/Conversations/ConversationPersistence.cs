using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.Extensions.DependencyInjection;
using SchoolGether.Application.Conversations;
using SchoolGether.Application.Academic;
using SchoolGether.Domain.Audit;
using SchoolGether.Domain.Conversations;
using SchoolGether.Infrastructure.Persistence;
namespace SchoolGether.Infrastructure.Conversations;
public static class ConversationDependencyInjection
{
    public static IServiceCollection AddConversations(this IServiceCollection services) => services.AddScoped<ConversationService>().AddScoped<IConversationStore, ConversationStore>().AddScoped<IConversationFileStore, ConversationFileStore>().AddScoped<IConversationFileUsageDirectory, ConversationFileUsageDirectory>();
}
internal sealed class ConversationWriteScope(SchoolGetherDbContext db, ConversationScope scope)
{
    private readonly Guid transaction = db.Database.CurrentTransaction?.TransactionId ?? throw new InvalidOperationException("ConversationTransactionRequired");
    private Conversation? conversation;
    private ConversationMessage? message;
    private ConversationOpenReceipt? receipt;
    internal void Bind(ConversationScope s, object entity)
    {
        if (!ReferenceEquals(s, scope) || db.Database.CurrentTransaction?.TransactionId != transaction) throw new InvalidOperationException("ConversationWriteDenied");
        switch (entity) {
            case Conversation c when conversation is null: conversation = c; break;
            case ConversationMessage m when message is null: message = m; break;
            case ConversationOpenReceipt r when receipt is null: receipt = r; break;
            default: throw new InvalidOperationException("ConversationWriteDenied");
        }
    }
    internal bool Allows(EntityEntry e)
    {
        if (db.Database.CurrentTransaction?.TransactionId != transaction || e.State != EntityState.Added) return false;
        if (e.Entity is AuditEntry a)
            return a.ActorId == scope.ActorId && a.InstitutionId == scope.InstitutionId && a.Action == "conversation." + scope.Operation && a.Result == "success" && a.Target == (scope.Operation == "open" && receipt is not null ? "conversation:" + receipt.ClientId.ToString("D") : "conversation.message:" + message?.ClientId.ToString("D"));
        return e.Entity switch {
            Conversation c => ReferenceEquals(c, conversation) && scope.Operation == "open" && c.InstitutionId == scope.InstitutionId && c.CreatedBy == scope.ActorId && (c.FirstUserId == scope.ActorId || c.SecondUserId == scope.ActorId),
            ConversationMessage m => ReferenceEquals(m, message) && scope.Operation == "send" && m.InstitutionId == scope.InstitutionId && m.AuthorId == scope.ActorId,
            ConversationOpenReceipt r => ReferenceEquals(r, receipt) && scope.Operation == "open" && r.InstitutionId == scope.InstitutionId && r.ActorId == scope.ActorId && r.Conversation.InstitutionId == scope.InstitutionId && (r.Conversation.FirstUserId == r.ActorId || r.Conversation.SecondUserId == r.ActorId),
            _ => false
        };
    }
}
internal sealed class ConversationStore(SchoolGetherDbContext db) : IConversationStore
{
    public bool WriteOutcomeUncertain { get; private set; }
    IQueryable<Conversation> Own(ConversationScope s) => db.Conversations.Where(x => x.InstitutionId == s.InstitutionId && (x.FirstUserId == s.ActorId || x.SecondUserId == s.ActorId));
    public async Task<ConversationPage> ListAsync(ConversationScope s, IQueryable<ConversationRecipient> recipients, string search, int page, int size, CancellationToken ct)
    {
        var q = from c in Own(s).AsNoTracking()
                join r in recipients on (c.FirstUserId == s.ActorId ? c.SecondUserId : c.FirstUserId) equals r.Id
                where search == "" || r.Name.ToLower().Contains(search.ToLower()) || db.ConversationMessages.Any(m => m.ConversationId == c.Id && m.Text.Contains(search))
                select new { c.Id, RecipientId=r.Id, RecipientName=r.Name, c.CreatedAt };
        var total = await q.CountAsync(ct);
        var items = await q.OrderByDescending(c => c.Id).Skip((page-1)*size).Take(size)
            .Select(c=>new ConversationListItem(c.Id,c.RecipientId,c.RecipientName,c.CreatedAt)).ToArrayAsync(ct);
        return new(items,total);
    }
    public Task<bool> AuthorizedAsync(ConversationScope s, IQueryable<ConversationRecipient> recipients, int id, CancellationToken ct) => Own(s).AnyAsync(c => c.Id == id && recipients.Any(r => r.Id == (c.FirstUserId == s.ActorId ? c.SecondUserId : c.FirstUserId)),ct);
    public async Task<Conversation?> FindForSendAsync(ConversationScope s, int id, CancellationToken ct)
    {
        if(s.Operation!="send" || db.Database.CurrentTransaction is null || db.ConversationScope is null)throw new InvalidOperationException("ConversationWriteDenied");
        if(db.Database.ProviderName!="Microsoft.EntityFrameworkCore.Sqlite")
        {
            // Text and attachment sends take the institutional lock before the
            // conversation, matching quota uploads and preventing lock inversion.
            var tenantLock = SchoolGether.Infrastructure.Academic.ConversationLockSql.ForServer($"SELECT id AS Value FROM institution WHERE id={s.InstitutionId} FOR SHARE", db.Database.GetDbConnection().ServerVersion);
            await db.Database.SqlQuery<int>(tenantLock).ToArrayAsync(ct);
            // Hold this exact conversation until commit. Otherwise an auto-increment
            // ID allocated by an uncommitted send could fall behind an afterId cursor.
            await db.Database.SqlQuery<int>($"SELECT id AS Value FROM conversation WHERE institution_id={s.InstitutionId} AND id={id} AND (first_user_id={s.ActorId} OR second_user_id={s.ActorId}) FOR UPDATE").ToArrayAsync(ct);
        }
        return await Own(s).AsNoTracking().SingleOrDefaultAsync(x=>x.Id==id,ct);
    }
    public Task<Conversation?> FindPairAsync(ConversationScope s, int recipient, CancellationToken ct) => Own(s).AsNoTracking().SingleOrDefaultAsync(x => x.FirstUserId == Math.Min(s.ActorId, recipient) && x.SecondUserId == Math.Max(s.ActorId, recipient), ct);
    public Task<ConversationOpenReceipt?> FindOpenKeyAsync(ConversationScope s, Guid key, CancellationToken ct) => db.ConversationOpenReceipts.AsNoTracking().SingleOrDefaultAsync(x => x.InstitutionId == s.InstitutionId && x.ActorId == s.ActorId && x.ClientId == key, ct);
    public Task<ConversationMessage?> FindMessageKeyAsync(ConversationScope s, Guid key, CancellationToken ct) => db.ConversationMessages.AsNoTracking().SingleOrDefaultAsync(x => x.InstitutionId == s.InstitutionId && x.AuthorId == s.ActorId && x.ClientId == key, ct);
    public async Task<IReadOnlyList<ConversationMessage>> MessagesAsync(ConversationScope s, IQueryable<ConversationRecipient> recipients, int id, int? before, int? after, int size, CancellationToken ct)
    {
        var query = db.ConversationMessages.AsNoTracking().Where(x => x.InstitutionId == s.InstitutionId && x.ConversationId == id && (!before.HasValue || x.Id < before) && (!after.HasValue || x.Id > after) && Own(s).Any(c => c.Id == x.ConversationId && recipients.Any(r => r.Id == (c.FirstUserId == s.ActorId ? c.SecondUserId : c.FirstUserId))));
        if (after.HasValue) return await query.OrderBy(x => x.Id).Take(size).ToArrayAsync(ct);
        return (await query.OrderByDescending(x => x.Id).Take(size).ToArrayAsync(ct)).Reverse().ToArray();
    }
    public void Add(ConversationScope s, Conversation c) { (db.ConversationScope ?? throw new InvalidOperationException("ConversationWriteDenied")).Bind(s, c); db.Conversations.Add(c); }
    public void Add(ConversationScope s, ConversationOpenReceipt r) { (db.ConversationScope ?? throw new InvalidOperationException("ConversationWriteDenied")).Bind(s, r); if (r.Conversation.Id != 0) db.Attach(r.Conversation); db.ConversationOpenReceipts.Add(r); }
    public void Add(ConversationScope s, ConversationMessage m) { (db.ConversationScope ?? throw new InvalidOperationException("ConversationWriteDenied")).Bind(s, m); db.ConversationMessages.Add(m); }
    public async Task<T> ExecuteAsync<T>(ConversationScope s, Func<CancellationToken, Task<T>> action, CancellationToken ct)
    {
        if (db.Database.CurrentTransaction is not null || db.ConversationScope is not null) throw new InvalidOperationException("ConversationWriteDenied");
        WriteOutcomeUncertain = false;
        for (var attempt = 0; ; attempt++)
        {
            await using var tx = await db.Database.BeginTransactionAsync(db.Database.ProviderName == "Microsoft.EntityFrameworkCore.Sqlite" ? System.Data.IsolationLevel.Serializable : System.Data.IsolationLevel.ReadCommitted, ct); db.ConversationScope = new(db, s);
            try { var result = await action(ct); await db.SaveChangesAsync(ct); WriteOutcomeUncertain = true; await tx.CommitAsync(ct); WriteOutcomeUncertain = false; return result; }
            catch (DbUpdateException e) when (attempt == 0 && (e.InnerException is MySql.Data.MySqlClient.MySqlException { Number: 1062 or 1213 or 1205 } || e.InnerException?.GetType().FullName == "Microsoft.Data.Sqlite.SqliteException"))
            { await tx.RollbackAsync(CancellationToken.None); db.ChangeTracker.Clear(); }
            catch { await tx.RollbackAsync(CancellationToken.None); db.ChangeTracker.Clear(); throw; }
            finally { db.ConversationScope = null; }
        }
    }
}
