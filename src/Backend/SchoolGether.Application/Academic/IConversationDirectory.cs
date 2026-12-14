namespace SchoolGether.Application.Academic;
public sealed class ConversationRecipient { public int Id { get; init; } public string Name { get; init; } = ""; }
// Composable server-side projection: callers cannot choose actor or institution.
public interface IConversationDirectory
{
    Task<IQueryable<ConversationRecipient>> QueryAsync(CancellationToken ct);
    Task<(IReadOnlyList<ConversationRecipient> Items, int Total)> PageAsync(string search, int page, int size, CancellationToken ct);
    Task<bool> LockForWriteAsync(int recipientId, CancellationToken ct);
}
