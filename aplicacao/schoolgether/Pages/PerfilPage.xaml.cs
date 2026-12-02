using schoolgether.Services;

namespace schoolgether.Pages
{
    public partial class PerfilPage : ContentPage
    {
        public PerfilPage()
        {
            InitializeComponent();
        }

        protected override void OnAppearing()
        {
            base.OnAppearing();
            Mostrar();
            _ = Animacoes.EntrarAsync(Raiz);
        }

        private static bool Escuro => Application.Current?.RequestedTheme == AppTheme.Dark;

        private void Mostrar()
        {
            Header.Atualizar();
            var conta = SessionService.Current;
            if (conta is null)
                return;

            NomeLabel.Text = conta.Nome;
            PerfilLabel.Text = conta.Rotulo;
            EmailLabel.Text = conta.Email;
            InstituicaoLabel.Text = EscolaService.Instituicao;

            var turmas = EscolaService.TurmasDe(conta).Count();
            var materiais = conta.Role == "docente"
                ? EscolaService.Materiais.Count(m => m.Autor == EscolaService.NomeDocente)
                : EscolaService.Materiais.Count(m => m.Publicado && m.TurmaId == "A");
            var media = EscolaService.Media(EscolaService.Notas.Select(n => n.Valor));
            ResumoLabel.Text = conta.Role == "instituicao"
                ? $"{InstituicaoService.Professores.Count} professores · {InstituicaoService.TotalAlunos} alunos · {EscolaService.Turmas.Length} turmas"
                : conta.Role == "docente"
                ? $"{turmas} turmas · {materiais} materiais criados"
                : $"{turmas} turma · {materiais} materiais · média {(media is { } v ? EscolaService.Formatar(v) : "–")}";

            TemaBtn.Text = Escuro ? "Usar modo claro" : "Usar modo escuro";
            TrocarBtn.Text = conta.Role == "docente" ? "Ver área do aluno" : "Ver área do docente";
            TrocarBtn.IsVisible = conta.Role != "instituicao";
        }

        private void OnTemaClicked(object? sender, EventArgs e)
        {
            ThemeService.Apply(Escuro ? ThemeChoice.Claro : ThemeChoice.Escuro);
            Mostrar();
        }

        // Só demonstração: troca entre as duas contas de exemplo sem voltar ao login
        private void OnTrocarClicked(object? sender, EventArgs e)
        {
            SessionService.Set(SessionService.Current?.Role == "docente" ? AuthService.Aluno : AuthService.Docente);
            Mostrar();
        }

        private async void OnSairClicked(object? sender, EventArgs e)
        {
            SessionService.Clear();
            await Shell.Current.GoToAsync("//Login");
        }
    }
}
