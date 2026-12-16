using SchoolGether.Domain.Conversations;
namespace SchoolGether.Application.Conversations;

public interface IConversationFileUsageDirectory
{
    Task<long> UsageAsync(int institutionId, CancellationToken ct);
    Task<bool> IsReferencedAsync(string key, CancellationToken ct);
}
public interface IConversationFileStore
{
    bool WriteOutcomeUncertain { get; }
    Task LockQuotaAsync(ConversationScope scope, CancellationToken ct);
    Task<long> UsageAsync(int institutionId, CancellationToken ct);
    Task<ConversationMessage?> FindReadableAsync(ConversationScope scope, IQueryable<SchoolGether.Application.Academic.ConversationRecipient> recipients, int id, int messageId, CancellationToken ct);
}
public sealed partial class ConversationService
{
    public async Task<ConversationMessage> SendFileAsync(int id, Guid key, string? text, string name, Stream content, CancellationToken ct)
    {
        var s=await Scope("send",ct);
        if(id<=0 || key==Guid.Empty || (text?.Trim().Length ?? 0)>8000)throw new ConversationException("InvalidInput");
        if(!await store.AuthorizedAsync(s,await directory.QueryAsync(ct),id,ct))throw new ConversationException("NotFound");
        if(files is null || storage?.Enabled!=true)throw new SchoolGether.Domain.Learning.LearningMaterialException("FilesDisabled");
        var prepared=await storage.SaveAsync(name,content,ct);var persisted=false;
        try
        {
            var candidate=ConversationMessage.CreateWithFile(s.InstitutionId,id,s.ActorId,key,text,clock.GetUtcNow().UtcDateTime,prepared.Key,prepared.Name,prepared.ContentType,prepared.Size,prepared.Hash);
            var result=await store.ExecuteAsync(s,async token=>
            {
                // Reserve the shared institutional quota before any entity locks.
                await files.LockQuotaAsync(s,token);
                var c=await store.FindForSendAsync(s,id,token)??throw new ConversationException("NotFound");
                if(!await directory.LockForWriteAsync(Other(c,s.ActorId),token))throw new ConversationException("NotFound");
                var previous=await store.FindMessageKeyAsync(s,key,token);
                if(previous is not null)
                {
                    if(previous.ConversationId!=id || previous.Text!=candidate.Text || previous.FileHash!=prepared.Hash || previous.FileName!=prepared.Name || previous.FileContentType!=prepared.ContentType || previous.FileSize!=prepared.Size)throw new ConversationException("VersionConflict");
                    return previous;
                }
                if(await files.UsageAsync(s.InstitutionId,token)>100L*1024*1024-prepared.Size)throw new SchoolGether.Domain.Learning.LearningMaterialException("FileQuotaExceeded");
                store.Add(s,candidate);audit.Append(new(new(s.ActorId,s.ActorName),"conversation.send","conversation.message:"+key.ToString("D"),"success","Confirmed",s.InstitutionId));return candidate;
            },ct);
            persisted=result.FileKey==prepared.Key;return result;
        }
        finally
        {
            try { if(!persisted && !files.WriteOutcomeUncertain)await storage.DeleteAsync(prepared.Key,CancellationToken.None); }
            finally { storage.Release(prepared.Key); }
        }
    }
    public async Task<(Stream Content,string Name,string ContentType)> DownloadFileAsync(int id,int messageId,CancellationToken ct)
    {
        var s=await Scope("read",ct);
        if(id<=0 || messageId<=0)throw new ConversationException("InvalidInput");
        if(files is null || storage?.Enabled!=true)throw new SchoolGether.Domain.Learning.LearningMaterialException("FilesDisabled");
        var m=await files.FindReadableAsync(s,await directory.QueryAsync(ct),id,messageId,ct);
        if(m?.FileKey is null)throw new ConversationException("NotFound");
        return(await storage.OpenAsync(m.FileKey,ct),m.FileName!,m.FileContentType!);
    }
}

