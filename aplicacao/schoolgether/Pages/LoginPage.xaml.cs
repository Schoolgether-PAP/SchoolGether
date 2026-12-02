using System.Text.RegularExpressions;
using schoolgether.Services;

namespace schoolgether.Pages
{
    public partial class LoginPage : ContentPage
    {
        private static readonly Regex EmailValido = new(@"^[^\s@]+@[^\s@]+\.[^\s@]+$", RegexOptions.Compiled);

        private int _falhas;

        public LoginPage()
        {
            InitializeComponent();
        }

        protected override void OnAppearing()
        {
            base.OnAppearing();

            // a página fica em memória depois de terminar a sessão: limpa o que ficou escrito
            EmailEntry.Text = string.Empty;
            SenhaEntry.Text = string.Empty;
            SenhaEntry.IsPassword = true;
            MostrarBtn.Text = "Mostrar";
            MostrarErro(EmailErro, null);
            MostrarErro(SenhaErro, null);
            MostrarErro(FormErro, null);
            _falhas = 0;
        }

        private void OnMostrarClicked(object? sender, EventArgs e)
        {
            SenhaEntry.IsPassword = !SenhaEntry.IsPassword;
            MostrarBtn.Text = SenhaEntry.IsPassword ? "Mostrar" : "Esconder";
        }

        private async void OnEntrarClicked(object? sender, EventArgs e)
        {
            MostrarErro(FormErro, null);

            var email = EmailEntry.Text?.Trim() ?? string.Empty;
            var senha = SenhaEntry.Text ?? string.Empty;

            var erroEmail = email.Length == 0
                ? "Indica o teu e-mail."
                : EmailValido.IsMatch(email) ? null : "Este e-mail não parece válido.";
            var erroSenha = senha.Length == 0 ? "Indica a tua palavra-passe." : null;

            MostrarErro(EmailErro, erroEmail);
            MostrarErro(SenhaErro, erroSenha);

            if (erroEmail is not null || erroSenha is not null)
            {
                SemanticScreenReader.Announce(erroEmail ?? erroSenha!);
                (erroEmail is not null ? EmailEntry : SenhaEntry).Focus();
                return;
            }

            EntrarBtn.IsEnabled = false;
            EntrarBtn.Text = "A entrar…";

            try
            {
                // contas @exemplo.test: demonstração local; as restantes entram pela API (base de dados online)
                var demo = email.EndsWith("@exemplo.test", StringComparison.OrdinalIgnoreCase);
                var conta = demo ? AuthService.Entrar(email, senha) : null;

                if (!demo)
                {
                    Preferences.Default.Remove("sessao_api");
                    var (resultado, contaApi) = await ApiService.EntrarAsync(email, senha);
                    var aviso = resultado switch
                    {
                        ApiService.Resultado.SemLigacao => "Sem ligação ao servidor. Verifica a internet e tenta outra vez.",
                        ApiService.Resultado.Limite => "Demasiadas tentativas. Espera um pouco e tenta outra vez.",
                        ApiService.Resultado.Erro => "O servidor não respondeu como esperado. Tenta mais tarde.",
                        _ => null
                    };
                    if (aviso is not null)
                    {
                        LogService.Aviso("Sessão", $"Entrada pela API falhou: {resultado}");
                        MostrarErro(FormErro, aviso);
                        SemanticScreenReader.Announce(aviso);
                        return;
                    }
                    conta = contaApi;
                }

                if (conta is null)
                {
                    _falhas++;
                    LogService.Aviso("Sessão", "Tentativa de entrada falhada");

                    // pausa crescente após falhas repetidas (só demonstração; o limite a sério é no servidor)
                    await Task.Delay(Math.Min(_falhas, 4) * 400);

                    MostrarErro(FormErro, "E-mail ou palavra-passe incorretos.");
                    SemanticScreenReader.Announce("E-mail ou palavra-passe incorretos.");
                    SenhaEntry.Text = string.Empty;
                    SenhaEntry.Focus();
                    return;
                }

                if (PlataformaService.SuspensaoAtiva(conta.Nome) is { } suspensao)
                {
                    var ate = suspensao.Fim is { } f ? $" até {f:dd/MM/yyyy}" : string.Empty;
                    MostrarErro(FormErro, $"Conta suspensa{ate}. Motivo: {suspensao.Motivo}. Fala com a tua escola.");
                    LogService.Aviso("Sessão", "Entrada recusada: conta suspensa");
                    return;
                }

                LogService.Info("Sessão", $"Entrada com a conta de {conta.Rotulo.ToLowerInvariant()}");
                SessionService.Set(conta);
                await Shell.Current.GoToAsync(AppShell.RotaInicial(conta.Role));
            }
            finally
            {
                EntrarBtn.IsEnabled = true;
                EntrarBtn.Text = "Entrar";
            }
        }

        private static void MostrarErro(Label etiqueta, string? mensagem)
        {
            etiqueta.Text = mensagem ?? string.Empty;
            etiqueta.IsVisible = !string.IsNullOrEmpty(mensagem);
        }
    }
}
