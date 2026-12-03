using schoolgether.Models;

namespace schoolgether.Services
{
    // Sessão de demonstração: guarda só quem entrou (função, nome e e-mail), nunca a senha.
    public static class SessionService
    {
        private const string RoleKey = "sessao_role";
        private const string NomeKey = "sessao_nome";
        private const string EmailKey = "sessao_email";

        public static Conta? Current
        {
            get
            {
                var role = Preferences.Default.Get(RoleKey, string.Empty);
                if (role.Length == 0)
                    return null;

                return new Conta(
                    role,
                    Preferences.Default.Get(NomeKey, string.Empty),
                    Preferences.Default.Get(EmailKey, string.Empty));
            }
        }

        public static UserProfile? Profile => Current is { } conta ? UserProfile.FromConta(conta) : null;

        public static void Set(Conta conta)
        {
            Preferences.Default.Set(RoleKey, conta.Role);
            Preferences.Default.Set(NomeKey, conta.Nome);
            Preferences.Default.Set(EmailKey, conta.Email);
        }

        public static void Clear()
        {
            Preferences.Default.Remove(RoleKey);
            Preferences.Default.Remove(NomeKey);
            Preferences.Default.Remove(EmailKey);
            Preferences.Default.Remove("modo_suporte");
            LembretesService.CancelarTodos();
            if (ApiService.Ligado) _ = ApiService.SairAsync();
        }
    }
}
