using schoolgether.Services;

namespace schoolgether.Pages
{
    public partial class PainelPage : ContentPage
    {
        private const string Todas = "Todas";
        private string _filtro = Todas;
        private bool _tudo;

        public PainelPage()
        {
            InitializeComponent();
        }

        protected override void OnAppearing()
        {
            base.OnAppearing();
            Carregar();
            _ = Animacoes.EntrarAsync(Raiz);
        }

        private void Carregar()
        {
            Header.Atualizar();
            SubtituloLabel.Text = $"{EscolaService.Instituicao} · ano letivo {EscolaService.AnoLetivoAtual}";

            Animacoes.Contar(ProfessoresNum, InstituicaoService.Professores.Count);
            Animacoes.Contar(AlunosNum, InstituicaoService.TotalAlunos);
            Animacoes.Contar(TurmasNum, EscolaService.Turmas.Length);
            Animacoes.Contar(MateriaisNum, EscolaService.Materiais.Count(m => m.Publicado && m.AnoLetivo == EscolaService.AnoLetivoAtual));

            var usadas = InstituicaoService.ContasUsadas;
            var limite = InstituicaoService.LimiteContas;
            var pct = Math.Min(100, usadas * 100 / limite);
            ContasBarra.Progress = 0;
            _ = ContasBarra.ProgressTo(pct / 100.0, 700, Easing.CubicOut);
            PlanoLabel.Text = PlataformaService.PlanoAtual.Nome;
            ContasLabel.Text = $"{usadas} de {limite} contas usadas ({pct}%) · {limite - usadas} livres";

            FiltrosLista.Children.Clear();
            foreach (var opcao in new[] { Todas, "Professores", "Alunos", "Turmas", "Materiais" })
            {
                var botao = new Button
                {
                    Text = opcao, FontSize = 13, Padding = new Thickness(14, 6), MinimumHeightRequest = 36, CornerRadius = 18,
                    StyleClass = new[] { opcao == _filtro ? "SegmentoAtivo" : "SegmentoInativo" }
                };
                botao.Clicked += (_, _) => { _filtro = opcao; Carregar(); };
                FiltrosLista.Children.Add(botao);
            }

            var atividades = InstituicaoService.Atividades.Where(a => _filtro == Todas || a.Tipo == _filtro).ToList();
            var visiveis = _tudo ? atividades : atividades.Take(5).ToList();
            BindableLayout.SetItemsSource(AtividadeLista, visiveis.Select(a => new Atividade
            {
                Quando = a.Quando, Texto = a.Texto, Tipo = $"{a.Tipo} · {InstituicaoService.QuandoTexto(a.Quando)}"
            }).ToList());
            MaisBtn.IsVisible = atividades.Count > 5;
            MaisBtn.Text = _tudo ? "Mostrar menos" : $"Ver toda a atividade ({atividades.Count})";
        }

        private void OnRefreshing(object? sender, EventArgs e)
        {
            Carregar();
            Atualizar.IsRefreshing = false;
        }

        private void OnMaisClicked(object? sender, EventArgs e) { _tudo = !_tudo; Carregar(); }

        private async void OnAdicionarClicked(object? sender, EventArgs e) => await Shell.Current.GoToAsync("EditarProfessor");

        private async void OnProfessoresTapped(object? sender, TappedEventArgs e) => await Shell.Current.GoToAsync("//Professores");

        private async void OnAlunosTapped(object? sender, TappedEventArgs e) => await Shell.Current.GoToAsync("//Alunos");

        private async void OnTurmasTapped(object? sender, TappedEventArgs e) => await Shell.Current.GoToAsync("//TurmasEscola");
    }
}
