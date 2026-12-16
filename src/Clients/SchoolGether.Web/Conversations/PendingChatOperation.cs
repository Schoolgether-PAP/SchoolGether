namespace SchoolGether.Web.Conversations;

// Persist before transmission, scoped by API, institution and actor. Never store session tokens.
public sealed record PendingChatOperation(string Kind, Guid Key, string Text, int ConversationId, int RecipientId, string RecipientName, string? FileName=null, long FileSize=0, string? FileHash=null);
