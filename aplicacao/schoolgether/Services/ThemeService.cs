namespace schoolgether.Services
{
    public enum ThemeChoice
    {
        Automatico,
        Claro,
        Escuro
    }

    public static class ThemeService
    {
        private const string PreferenceKey = "theme_choice";

        public static ThemeChoice Saved =>
            (ThemeChoice)Preferences.Default.Get(PreferenceKey, (int)ThemeChoice.Automatico);

        public static void Apply(ThemeChoice choice)
        {
            Preferences.Default.Set(PreferenceKey, (int)choice);
            ApplyToApp(choice);
        }

        public static void ApplySaved() => ApplyToApp(Saved);

        private static void ApplyToApp(ThemeChoice choice)
        {
            if (Application.Current is null)
                return;

            Application.Current.UserAppTheme = choice switch
            {
                ThemeChoice.Claro => AppTheme.Light,
                ThemeChoice.Escuro => AppTheme.Dark,
                _ => AppTheme.Unspecified
            };
        }
    }
}
