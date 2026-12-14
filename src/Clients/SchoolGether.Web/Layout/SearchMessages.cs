using System.Resources;

namespace SchoolGether.Web.Layout;

internal static class SearchMessages
{
    private static readonly ResourceManager Resources = new("SchoolGether.Web.Layout.SearchMessages", typeof(SearchMessages).Assembly);
    internal static string Get(string key) => Resources.GetString(key) ?? key;
}
