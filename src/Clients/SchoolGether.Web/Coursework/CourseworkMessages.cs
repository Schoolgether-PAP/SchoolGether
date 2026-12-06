using System.Globalization;
using System.Resources;
namespace SchoolGether.Web.Coursework;
internal static class CourseworkMessages
{
    static readonly ResourceManager Manager = new("SchoolGether.Web.Coursework.CourseworkMessages", typeof(CourseworkMessages).Assembly);
    public static string Get(string key) => Manager.GetString(key, CultureInfo.CurrentUICulture) ?? key;
}
