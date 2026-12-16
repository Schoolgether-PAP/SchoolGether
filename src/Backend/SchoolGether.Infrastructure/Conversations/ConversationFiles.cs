using Microsoft.EntityFrameworkCore;
using SchoolGether.Application.Conversations;
using SchoolGether.Application.Academic;
using SchoolGether.Application.Learning;
using SchoolGether.Application.Coursework;
using SchoolGether.Domain.Conversations;
using SchoolGether.Infrastructure.Persistence;
namespace SchoolGether.Infrastructure.Conversations;
internal sealed class ConversationFileUsageDirectory(SchoolGetherDbContext db):IConversationFileUsageDirectory
{
    public Task<long> UsageAsync(int institutionId,CancellationToken ct)=>db.ConversationMessages.IgnoreQueryFilters().Where(x=>x.InstitutionId==institutionId).SumAsync(x=>x.FileSize??0,ct);
    public Task<bool> IsReferencedAsync(string key,CancellationToken ct)=>db.ConversationMessages.IgnoreQueryFilters().AnyAsync(x=>x.FileKey==key,ct);
}
internal sealed class ConversationFileStore(SchoolGetherDbContext db,IConversationStore store,ILearningFileUsageDirectory learning,ICourseworkFileUsageDirectory coursework,IConversationFileUsageDirectory conversations):IConversationFileStore
{
    public bool WriteOutcomeUncertain=>store.WriteOutcomeUncertain;
    public async Task LockQuotaAsync(ConversationScope s,CancellationToken ct)
    {
        if(db.Database.CurrentTransaction is null)throw new InvalidOperationException("ConversationTransactionRequired");
        if(db.Database.ProviderName=="Microsoft.EntityFrameworkCore.Sqlite")return;
        await db.Database.SqlQuery<int>($"SELECT id AS Value FROM institution WHERE id={s.InstitutionId} FOR UPDATE").ToArrayAsync(ct);
    }
    public async Task<long> UsageAsync(int tenant,CancellationToken ct)=>await learning.UsageAsync(tenant,ct)+await coursework.UsageAsync(tenant,ct)+await conversations.UsageAsync(tenant,ct);
    public Task<ConversationMessage?> FindReadableAsync(ConversationScope s,IQueryable<ConversationRecipient> recipients,int id,int messageId,CancellationToken ct)=>db.ConversationMessages.AsNoTracking().SingleOrDefaultAsync(m=>m.InstitutionId==s.InstitutionId && m.ConversationId==id && m.Id==messageId && db.Conversations.Any(c=>c.InstitutionId==s.InstitutionId && c.Id==id && (c.FirstUserId==s.ActorId || c.SecondUserId==s.ActorId) && recipients.Any(r=>r.Id==(c.FirstUserId==s.ActorId?c.SecondUserId:c.FirstUserId))),ct);
}

