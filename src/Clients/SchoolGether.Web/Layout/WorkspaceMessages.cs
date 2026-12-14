using System.Resources;
namespace SchoolGether.Web.Layout;
internal static class WorkspaceMessages
{
    private static readonly ResourceManager Resources = new("SchoolGether.Web.Layout.WorkspaceMessages", typeof(WorkspaceMessages).Assembly);
    internal static string Get(string key) => Resources.GetString(key) ?? key;
}
