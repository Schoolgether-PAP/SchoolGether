using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using schoolgether.Models;

namespace schoolgether.Services
{
    // Ligação à API SchoolGether (base de dados online).
    // O access token fica só em memória; o refresh token fica no SecureStorage. A palavra-passe nunca é guardada.
    public static class ApiService
    {
        public const string BaseUrl = "https://schoolgether-api.runasp.net/";
        private const string RefreshKey = "schoolgether.refresh-token";

        private static readonly HttpClient Http = new() { BaseAddress = new Uri(BaseUrl), Timeout = TimeSpan.FromSeconds(20) };

        private static string? _accessToken;
        private static DateTime _expiraEm;

        public record AccountResponse(int Id, string Email, string Name, string Role, int? InstitutionId);
        private record TokenResponse(string AccessToken, DateTime AccessTokenExpiresAt, string RefreshToken, DateTime RefreshTokenExpiresAt, AccountResponse Account);
        public record MemberPageResponse(List<AccountResponse> Items, int Total, int Page, int PageSize);

        public enum Resultado { Ok, Invalido, SemLigacao, Limite, Erro }

        /// <summary>A sessão atual veio da API (e não das contas de demonstração).</summary>
        public static bool Ligado => Preferences.Default.Get("sessao_api", false);

        public static int? InstituicaoId { get; private set; }

        public static Conta ParaConta(AccountResponse a) => new(a.Role switch
        {
            "Teacher" => "docente",
            "InstitutionAdmin" => "instituicao",
            "PlatformAdmin" => "suporte",
            _ => "aluno"
        }, a.Name, a.Email);

        public static async Task<(Resultado, Conta?)> EntrarAsync(string email, string senha)
        {
            try
            {
                using var r = await Http.PostAsJsonAsync("api/v1/identity/login", new { Email = email, Password = senha });
                if (r.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.BadRequest or HttpStatusCode.Forbidden)
                    return (Resultado.Invalido, null);
                if (r.StatusCode == HttpStatusCode.TooManyRequests)
                    return (Resultado.Limite, null);
                if (!r.IsSuccessStatusCode)
                    return (Resultado.Erro, null);

                var t = await r.Content.ReadFromJsonAsync<TokenResponse>();
                if (t is null) return (Resultado.Erro, null);
                await GuardarAsync(t);
                Preferences.Default.Set("sessao_api", true);
                return (Resultado.Ok, ParaConta(t.Account));
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
            {
                return (Resultado.SemLigacao, null);
            }
        }

        /// <summary>Confirma a conta na API (renovando o acesso se for preciso) e atualiza a sessão.</summary>
        public static async Task<Conta?> AtualizarContaAsync()
        {
            var a = await GetAsync<AccountResponse>("api/v1/identity/me");
            if (a is null) return null;
            InstituicaoId = a.InstitutionId;
            var conta = ParaConta(a);
            SessionService.Set(conta);
            return conta;
        }

        /// <summary>Membros da instituição (só para administradores da instituição).</summary>
        public static Task<MemberPageResponse?> MembrosAsync(int pagina = 1) =>
            GetAsync<MemberPageResponse>($"api/v1/identity/users?page={pagina}&pageSize=100");

        public static async Task SairAsync()
        {
            Preferences.Default.Remove("sessao_api");
            _accessToken = null;
            InstituicaoId = null;
            var refresh = await LerRefreshAsync();
            SecureStorage.Default.Remove(RefreshKey);
            if (refresh is null) return;
            try { using var _ = await Http.PostAsJsonAsync("api/v1/identity/logout", new { RefreshToken = refresh }); }
            catch { /* a sessão termina neste dispositivo mesmo sem resposta */ }
        }

        private static async Task<T?> GetAsync<T>(string caminho) where T : class
        {
            for (var tentativa = 0; tentativa < 2; tentativa++)
            {
                if ((_accessToken is null || DateTime.UtcNow >= _expiraEm.AddSeconds(-30)) && !await RenovarAsync())
                    return null;
                try
                {
                    using var pedido = new HttpRequestMessage(HttpMethod.Get, caminho);
                    pedido.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _accessToken);
                    using var r = await Http.SendAsync(pedido);
                    if (r.StatusCode == HttpStatusCode.Unauthorized) { _accessToken = null; continue; }
                    if (!r.IsSuccessStatusCode) return null;
                    return await r.Content.ReadFromJsonAsync<T>();
                }
                catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
                {
                    LogService.Aviso("API", $"Sem ligação: {caminho}");
                    return null;
                }
            }
            return null;
        }

        private static async Task<bool> RenovarAsync()
        {
            var refresh = await LerRefreshAsync();
            if (refresh is null) return false;
            try
            {
                using var r = await Http.PostAsJsonAsync("api/v1/identity/refresh", new { RefreshToken = refresh });
                if (!r.IsSuccessStatusCode)
                {
                    if (r.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.BadRequest)
                        SecureStorage.Default.Remove(RefreshKey);
                    return false;
                }
                var t = await r.Content.ReadFromJsonAsync<TokenResponse>();
                if (t is null) return false;
                await GuardarAsync(t);
                return true;
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
            {
                return false;
            }
        }

        private static async Task GuardarAsync(TokenResponse t)
        {
            _accessToken = t.AccessToken;
            _expiraEm = t.AccessTokenExpiresAt.ToUniversalTime();
            InstituicaoId = t.Account.InstitutionId;
            await SecureStorage.Default.SetAsync(RefreshKey, t.RefreshToken);
        }

        private static async Task<string?> LerRefreshAsync()
        {
            try { return await SecureStorage.Default.GetAsync(RefreshKey); }
            catch { return null; }
        }
    }
}
