using System.Resources;

namespace SchoolGether.Web.Identity;

internal static class ProfilePhotoMessages
{
    private static readonly ResourceManager Resources = new("SchoolGether.Web.Identity.ProfilePhotoMessages", typeof(ProfilePhotoMessages).Assembly);
    internal static string Get(string key) => Resources.GetString(key) ?? key;
}
