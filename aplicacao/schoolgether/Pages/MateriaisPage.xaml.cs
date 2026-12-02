using schoolgether.Models;
using schoolgether.Services;

namespace schoolgether.Pages
{
    [QueryProperty(nameof(TurmaFiltro), "turma")]
    public partial class MateriaisPage : ContentPage
    {
        private const string Todas = "Todas";
        private string _filtro = Todas;
        private bool _aCarregar;

        public MateriaisPage()
        {
            InitializeComponent();
        }

        // Vem de "Ver materiais" numa turma: mostra só essa turma
        public string TurmaFiltro
        {
            set => _filtro = EscolaService.Turma(value)?.Nome ?? Todas;
        }

        protected override void OnAppearing()
        {
            base.OnAppearing();
            Header.Atualizar();

            var docente = SessionService.Current?.Role == "docente";
            PerfilLabel.IsVisible = docente;
            NovoBtn.IsVisible = docente;

            _aCarregar = true;
            var anos = EscolaService.AnosLetivos;
            var anterior = AnoPicker.SelectedItem as string;
            AnoPicker.ItemsSource = anos;
            AnoPicker.SelectedItem = anterior is not null && anos.Contains(anterior) ? anterior : EscolaService.AnoLetivoAtual;
            _aCarregar = false;

            Carregar();
            _ = Animacoes.EntrarAsync(Raiz);
        }

        private IEnumerable<string> Filtros()
        {
            var conta = SessionService.Current!;
            var turmas = EscolaService.TurmasDe(conta).ToList();
            var opcoes = new List<string> { Todas };
            if (conta.Role == "docente")
                opcoes.AddRange(turmas.Select(t => t.Nome));
            else
                opcoes.AddRange(turmas.SelectMany(t => t.Disciplinas.Select(d => d.Nome)));
            return opcoes;
        }

        private void DesenharFiltros()
        {
            FiltrosLista.Children.Clear();
            foreach (var opcao in Filtros())
            {
                var botao = new Button
                {
                    Text = opcao,
                    FontSize = 14,
                    Padding = new Thickness(16, 8),
                    MinimumHeightRequest = 40,
                    CornerRadius = 20,
                    StyleClass = new[] { opcao == _filtro ? "SegmentoAtivo" : "SegmentoInativo" }
                };
                botao.Clicked += (_, _) => { _filtro = opcao; Carregar(); };
                FiltrosLista.Children.Add(botao);
            }
        }

        private void Carregar()
        {
            if (_aCarregar || SessionService.Current is not { } conta)
                return;

            DesenharFiltros();

            var docente = conta.Role == "docente";
            var ano = AnoPicker.SelectedItem as string ?? EscolaService.AnoLetivoAtual;
            var texto = PesquisaEntry.Text?.Trim() ?? string.Empty;
            var turmas = EscolaService.TurmasDe(conta).ToDictionary(t => t.Id);

            var itens = EscolaService.Materiais
                .Where(m => m.AnoLetivo == ano && turmas.ContainsKey(m.TurmaId))
                .Where(m => docente ? m.Autor == EscolaService.NomeDocente : m.Publicado)
                .Where(m => _filtro == Todas || (docente ? turmas[m.TurmaId].Nome == _filtro : m.Disciplina == _filtro))
                .Where(m => texto.Length == 0
                    || m.Titulo.Contains(texto, StringComparison.OrdinalIgnoreCase)
                    || m.Descricao.Contains(texto, StringComparison.OrdinalIgnoreCase))
                .OrderByDescending(m => m.CriadoEm)
                .Select(m => new MaterialItem(
                    m.Id,
                    $"{turmas[m.TurmaId].Nome} · {m.Disciplina}",
                    m.Titulo,
                    docente ? string.Empty : m.Descricao,
                    m.Ligacao,
                    m.Publicado ? "Publicado" : "Rascunho",
                    m.Publicado ? "Passar a rascunho" : "Publicar",
                    !docente && !string.IsNullOrEmpty(m.Ligacao),
                    docente))
                .ToList();

            BindableLayout.SetItemsSource(MateriaisLista, itens);
            VazioCard.IsVisible = itens.Count == 0;
        }

        private void OnFiltroChanged(object? sender, EventArgs e) => Carregar();

        private void OnPesquisaChanged(object? sender, TextChangedEventArgs e) => Carregar();

        private static MaterialItem? ItemDe(object? sender) => (sender as BindableObject)?.BindingContext as MaterialItem;

        private async void OnMaterialTapped(object? sender, TappedEventArgs e)
        {
            if (sender is VisualElement toque) await Animacoes.ToqueAsync(toque);
            if (ItemDe(sender) is { } item)
                await Shell.Current.GoToAsync($"MaterialDetalhe?id={item.Id}");
        }

        private async void OnLigacaoClicked(object? sender, EventArgs e)
        {
            if (ItemDe(sender)?.Ligacao is { } ligacao && Uri.TryCreate(ligacao, UriKind.Absolute, out var uri) && uri.Scheme is "http" or "https")
                await Launcher.Default.OpenAsync(uri);
        }

        private void OnEstadoClicked(object? sender, EventArgs e)
        {
            if (ItemDe(sender) is not { } item)
                return;

            EscolaService.AlternarPublicado(item.Id);
            SemanticScreenReader.Announce(item.Estado == "Publicado" ? "Passou a rascunho" : "Publicado");
            Carregar();
        }

        private async void OnNovoClicked(object? sender, EventArgs e)
        {
            if (PlataformaService.SancaoAtiva(SessionService.Current?.Nome ?? "") is { } s && s.Tipo.StartsWith("Sem publicar"))
            {
                await DisplayAlertAsync("Publicação bloqueada", $"A escola aplicou uma restrição até {s.Fim:dd/MM}: {s.Motivo}", "OK");
                return;
            }
            await Shell.Current.GoToAsync("NovoMaterial");
        }

        private async void OnBibliotecaClicked(object? sender, EventArgs e) => await Shell.Current.GoToAsync("Biblioteca");
    }
}
