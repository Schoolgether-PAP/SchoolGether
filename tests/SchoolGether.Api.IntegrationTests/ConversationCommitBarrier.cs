using Microsoft.EntityFrameworkCore.Diagnostics;
using SchoolGether.Domain.Conversations;

namespace SchoolGether.Api.IntegrationTests;

// Pause after INSERT has allocated an ID, while the application's transaction
// remains uncommitted. This exposes commit inversion, not merely slow requests.
internal sealed class ConversationCommitBarrier : SaveChangesInterceptor
{
    public Guid FirstKey {get;set;}
    public TaskCompletionSource<int> Inserted {get;}=new(TaskCreationOptions.RunContinuationsAsynchronously);
    public TaskCompletionSource Release {get;}=new(TaskCreationOptions.RunContinuationsAsynchronously);
    public override async ValueTask<int> SavedChangesAsync(SaveChangesCompletedEventData data,int result,CancellationToken ct=default)
    {
        var first=data.Context!.ChangeTracker.Entries<ConversationMessage>().Select(x=>x.Entity).SingleOrDefault(x=>x.ClientId==FirstKey);
        if(first is not null && Inserted.TrySetResult(first.Id))await Release.Task.WaitAsync(TimeSpan.FromSeconds(20),ct);
        return result;
    }
}
