using System.Globalization;
namespace SchoolGether.Web.Coursework;
internal static class AssessmentValues
{
    public static bool TryNumber(string text,out decimal value)=>decimal.TryParse(text.Trim().Replace(',','.'),NumberStyles.AllowLeadingSign|NumberStyles.AllowDecimalPoint,CultureInfo.InvariantCulture,out value);
    public static string Number(decimal? value)=>value?.ToString(CultureInfo.CurrentCulture) ?? "";
}
