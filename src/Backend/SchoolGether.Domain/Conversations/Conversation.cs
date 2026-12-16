namespace SchoolGether.Domain.Conversations;

public sealed class ConversationException(string code) : Exception(code) { public string Code { get; } = code; }

public sealed class Conversation
{
    public int Id { get; private set; }
    public int InstitutionId { get; private set; }
    public int FirstUserId { get; private set; }
    public int SecondUserId { get; private set; }
    public int CreatedBy { get; private set; }
    public Guid ClientId { get; private set; }
    public DateTime CreatedAt { get; private set; }
    private Conversation() { }
    public static Conversation Create(int tenant, int first, int second, Guid key, DateTime now)
    {
        if (tenant <= 0 || first <= 0 || second <= 0 || first == second || key == Guid.Empty) throw new ConversationException("InvalidInput");
        return new() { InstitutionId = tenant, FirstUserId = Math.Min(first, second), SecondUserId = Math.Max(first, second), CreatedBy = first, ClientId = key, CreatedAt = now };
    }
}

public sealed class ConversationMessage
{
    public int Id { get; private set; }
    public int InstitutionId { get; private set; }
    public int ConversationId { get; private set; }
    public int AuthorId { get; private set; }
    public Guid ClientId { get; private set; }
    public string Text { get; private set; } = "";
    public string? FileKey { get; private set; }
    public string? FileName { get; private set; }
    public string? FileContentType { get; private set; }
    public long? FileSize { get; private set; }
    public string? FileHash { get; private set; }
    public DateTime CreatedAt { get; private set; }
    private ConversationMessage() { }
    public static ConversationMessage CreateWithFile(int tenant, int conversation, int author, Guid key, string? text, DateTime now, string fileKey, string name, string contentType, long size, string hash)
    {
        if (tenant <= 0 || conversation <= 0 || author <= 0 || key == Guid.Empty || (text?.Trim().Length ?? 0) > 8000 || fileKey.Length != 32 || string.IsNullOrWhiteSpace(name) || name.Length > 180 || string.IsNullOrWhiteSpace(contentType) || size is <= 0 or > 10 * 1024 * 1024 || hash.Length != 64) throw new ConversationException("InvalidInput");
        return new() { InstitutionId=tenant, ConversationId=conversation, AuthorId=author, ClientId=key, Text=text?.Trim() ?? "", CreatedAt=now, FileKey=fileKey, FileName=name, FileContentType=contentType, FileSize=size, FileHash=hash };
    }
    public static ConversationMessage Create(int tenant, int conversation, int author, Guid key, string text, DateTime now)
    {
        if (tenant <= 0 || conversation <= 0 || author <= 0 || key == Guid.Empty || string.IsNullOrWhiteSpace(text) || text.Trim().Length > 8000) throw new ConversationException("InvalidInput");
        return new() { InstitutionId = tenant, ConversationId = conversation, AuthorId = author, ClientId = key, Text = text.Trim(), CreatedAt = now };
    }
}



public sealed class ConversationOpenReceipt
{
    public int Id { get; private set; }
    public int InstitutionId { get; private set; }
    public int ActorId { get; private set; }
    public int RecipientId { get; private set; }
    public Guid ClientId { get; private set; }
    public int ConversationId { get; private set; }
    public Conversation Conversation { get; private set; } = null!;
    private ConversationOpenReceipt() { }
    public static ConversationOpenReceipt Create(int tenant, int actor, int recipient, Guid key, Conversation conversation)
    {
        if (tenant <= 0 || actor <= 0 || recipient <= 0 || actor == recipient || key == Guid.Empty || conversation.InstitutionId != tenant || !((conversation.FirstUserId == actor && conversation.SecondUserId == recipient) || (conversation.SecondUserId == actor && conversation.FirstUserId == recipient))) throw new ConversationException("InvalidInput");
        return new() { InstitutionId=tenant, ActorId=actor, RecipientId=recipient, ClientId=key, Conversation=conversation, ConversationId=conversation.Id };
    }
}
