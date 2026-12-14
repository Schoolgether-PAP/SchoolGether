using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace SchoolGether.Web.Conversations;

public partial class ChatWorkspace
{
    ElementReference conversationEnd;
    DotNetObjectReference<ChatWorkspace>? scrollReference;
    IJSObjectReference? scrollWatcher;
    string loadedSearch = "";
    bool moreLoading, moreFailed;
    bool HasMoreConversations => Active(generation) && loadedSearch == search && !loading && (long)page * 30 < total;

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (lifetime.IsCancellationRequested || module is null) return;
        try
        {
            if (scrollReference is null)
            {
                scrollReference = DotNetObjectReference.Create(this);
                scrollWatcher = await module.InvokeAsync<IJSObjectReference>("watchConversationList", lifetime.Token, conversationEnd, scrollReference);
            }
            if (scrollWatcher is not null) await scrollWatcher.InvokeVoidAsync("check", lifetime.Token);
        }
        catch (Exception ex) when (ex is JSException or OperationCanceledException or JSDisconnectedException) { }
    }

    [JSInvokable]
    public async Task MoreConversationsVisible(long expectedGeneration, long expectedRevision)
    {
        if (!Active(expectedGeneration) || expectedRevision != listRevision) return;
        var operation = LoadMore();
        await InvokeAsync(StateHasChanged);
        await operation;
        if (Active(expectedGeneration) && expectedRevision == listRevision) await InvokeAsync(StateHasChanged);
    }

    async Task LoadMore()
    {
        if (!Active(generation) || loading || moreLoading || busy || !HasMoreConversations) return;
        var g = generation; var revision = listRevision; var nextPage = page + 1; var query = loadedSearch;
        moreLoading = true; moreFailed = false;
        try
        {
            var next = await Api.ListAsync(query, nextPage, 30, lifetime.Token);
            if (!Active(g) || revision != listRevision) return;
            var previousCount = conversations.Length;
            conversations = conversations.Concat(next.Items).DistinctBy(x => x.Id).ToArray();
            total = next.Total; page = nextPage;
            // An empty/non-advancing page cannot trigger an endless observer request loop.
            if (conversations.Length == previousCount) total = Math.Min(total, page * 30);
        }
        catch { if (Active(g) && revision == listRevision) moreFailed = true; }
        finally { if (Active(g) && revision == listRevision) moreLoading = false; }
    }

    void DisposeScroll()
    {
        scrollReference?.Dispose();
        if (scrollWatcher is not null) _ = StopScroll();
    }
    async Task StopScroll()
    {
        try { if(scrollWatcher is { } watcher) { await watcher.InvokeVoidAsync("dispose"); await watcher.DisposeAsync(); } }
        catch (Exception ex) when (ex is JSException or JSDisconnectedException or ObjectDisposedException) { }
    }
}
