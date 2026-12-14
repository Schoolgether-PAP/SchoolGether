using System.Globalization;
using System.Resources;
namespace SchoolGether.Web.Conversations;
internal static class ChatMessages
{
    static readonly ResourceManager Manager = new("SchoolGether.Web.Conversations.ChatMessages", typeof(ChatMessages).Assembly);
    internal static string Get(string key) => Manager.GetString(key, CultureInfo.CurrentUICulture) ?? key;
}
