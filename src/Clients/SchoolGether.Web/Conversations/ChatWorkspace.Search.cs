using SchoolGether.Web.Layout;

namespace SchoolGether.Web.Conversations;

public partial class ChatWorkspace
{
    private IReadOnlyList<WorkspaceSearchSuggestion> ChatSuggestions =>
        string.IsNullOrWhiteSpace(search) || loadedSearch != search || loading ? [] :
        conversations.Where(item => item.RecipientName.Contains(search, StringComparison.OrdinalIgnoreCase))
            .Take(5).Select(item => new WorkspaceSearchSuggestion($"{generation}:{listRevision}:conversation:{item.Id}", item.RecipientName, T("PrivateConversation")))
            .Concat(recipients.Where(item => item.Name.Contains(search, StringComparison.OrdinalIgnoreCase) && !conversations.Any(conversation => conversation.RecipientId == item.Id))
                .Take(5).Select(item => new WorkspaceSearchSuggestion($"{generation}:{listRevision}:person:{item.Id}", item.Name, T("People"))))
            .ToArray();

    private void ChatSearchChanged(string value)
    {
        if (busy || pendingOpen is not null || !Active(generation)) return;
        search = value;
        ++listRevision;
        ++recipientRevision;
        recipients = [];
        recipientsOpen = false;
    }

    private async Task SearchChat(string value)
    {
        if (busy || pendingOpen is not null || !Active(generation)) return;
        search = value;
        await Search();
    }

    private async Task ChooseChatSuggestion(WorkspaceSearchSuggestion suggestion)
    {
        if (busy || pendingOpen is not null || !Active(generation) || loadedSearch != search) return;
        var parts = suggestion.Key.Split(':');
        if (parts.Length != 4 || parts[0] != generation.ToString() || parts[1] != listRevision.ToString() || !int.TryParse(parts[3], out var id)) return;
        if (parts[2] == "conversation" && conversations.FirstOrDefault(item => item.Id == id) is { } conversation)
            await Select(conversation);
        else if (parts[2] == "person" && recipients.FirstOrDefault(item => item.Id == id) is { } recipient)
            await Open(recipient);
    }
}
