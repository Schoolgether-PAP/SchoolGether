using System.Globalization;
using System.Resources;

namespace SchoolGether.Web.Activity;

internal static class ActivityMessages
{
    static readonly ResourceManager Manager = new("SchoolGether.Web.Activity.ActivityMessages", typeof(ActivityMessages).Assembly);
    public static string Get(string key) => Manager.GetString(key, CultureInfo.CurrentUICulture) ?? key;
}
