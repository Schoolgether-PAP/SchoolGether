using SchoolGether.Domain.Conversations;
using Xunit;

namespace SchoolGether.Domain.Tests;

public class ConversationTests
{
    [Fact]
    public void Pair_is_canonical_and_cannot_contain_the_same_account()
    {
        var conversation = Conversation.Create(4, 9, 3, Guid.NewGuid(), DateTime.UtcNow);
        Assert.Equal(3, conversation.FirstUserId);
        Assert.Equal(9, conversation.SecondUserId);
        Assert.Throws<ConversationException>(() => Conversation.Create(4, 3, 3, Guid.NewGuid(), DateTime.UtcNow));
    }

    [Fact]
    public void Message_requires_a_client_key_and_nonblank_bounded_text()
    {
        Assert.Throws<ConversationException>(() => ConversationMessage.Create(1, 2, 3, Guid.Empty, "hello", DateTime.UtcNow));
        Assert.Throws<ConversationException>(() => ConversationMessage.Create(1, 2, 3, Guid.NewGuid(), "  ", DateTime.UtcNow));
        Assert.Throws<ConversationException>(() => ConversationMessage.Create(1, 2, 3, Guid.NewGuid(), new string('x', 8001), DateTime.UtcNow));
        Assert.Equal("Olá", ConversationMessage.Create(1, 2, 3, Guid.NewGuid(), "  Olá  ", DateTime.UtcNow).Text);
    }
}
