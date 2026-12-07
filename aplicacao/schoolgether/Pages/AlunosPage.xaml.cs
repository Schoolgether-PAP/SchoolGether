using schoolgether.Models;
using schoolgether.Services;

namespace schoolgether.Pages
{
    [QueryProperty(nameof(TurmaFiltro), "turma")]
    public partial class AlunosPage : ContentPage
    {
        private const string Todas = "Todas";
        private string _filtro = Todas;
        private Dictionary<string, int> _ids = new();

        public AlunosPage()
        {
            InitializeComponent();
            var exportar = new Button { Text = "📤 Exportar lista (CSV)", StyleClass = new[] { "Contorno" } };
            exportar.Clicked += async (_, _) => await ExportarAsync();
            // logo a seguir a «Inscrever aluno», antes da pesquisa e da lista
            var inscrever = Raiz.Children.OfType<Button>().FirstOrDefault();
            Raiz.Children.Insert(inscrever is null ? 0 : Raiz.Children.IndexOf(inscrever) + 1, exportar);
        }

        /// <summary>Exporta os alunos que estão a ser mostrados (filtro e pesquisa), para o Excel.</summary>
        private async Task ExportarAsync()
        {
            var texto = PesquisaEntry.Text?.Trim() ?? string.Empty;
            var alunos = InstituicaoService.Alunos
                .Where(a => _filtro == Todas || a.TurmaId == _filtro)
                .Where(a => texto.Length == 0 || a.Nome.Contains(texto, StringComparison.OrdinalIgnoreCase) || a.Email.Contains(texto, StringComparison.OrdinalIgnoreCase))
                .OrderBy(a => a.TurmaId).ThenBy(a => a.Nome);
            var linhas = new List<IEnumerable<string?>> { new[] { "Nome", "Email", "Turma", "Ano", "Inscrito desde" } };
            linhas.AddRange(alunos.Select(a => new[] { a.Nome, a.Email, EscolaService.Turma(a.TurmaId)?.Nome, EscolaService.Turma(a.TurmaId)?.Ano, a.Desde.ToString("dd/MM/yyyy") }));
            try
            {
                var caminho = System.IO.Path.Combine(FileSystem.CacheDirectory, $"alunos-{(_filtro == Todas ? "todos" : _filtro)}-{DateTime.Now:yyyyMMdd}.csv");
                await File.WriteAllTextAsync(caminho, Regras.Csv(linhas), new System.Text.UTF8Encoding(true));
                await Share.Default.RequestAsync(new ShareFileRequest { Title = "Lista de alunos", File = new ShareFile(caminho) });
                InstituicaoService.Registar("Alunos", $"Exportou a lista de alunos ({linhas.Count - 1})");
            }
            catch (Exception ex)
            {
                LogService.Aviso("Alunos", $"Não foi possível exportar: {ex.GetType().Name}");
                await DisplayAlertAsync("Ups", "Não foi possível exportar a lista.", "OK");
            }
        }

        public string TurmaFiltro
        {
            set => _filtro = string.IsNullOrEmpty(value) ? Todas : value;
        }

        protected override void OnAppearing()
        {
            base.OnAppearing();
            Header.Atualizar();
            Carregar();
            _ = Animacoes.EntrarAsync(Raiz);
            _ = CarregarDaBaseDeDadosAsync();
        }

        private Border? _cartaoApi;

        // Contas reais da instituição, vindas da API (só quando a sessão é da base de dados)
        private async Task CarregarDaBaseDeDadosAsync()
        {
            if (!ApiService.Ligado || SessionService.Current?.Role != "instituicao") return;
            if (_cartaoApi is not null) Raiz.Children.Remove(_cartaoApi);

            var lista = new VerticalStackLayout { Spacing = 10 };
            lista.Add(Controls.Ui.Subtitulo("🗄️ Contas na base de dados"));
            var estado = Controls.Ui.Discreto("A carregar…");
            lista.Add(estado);
            _cartaoApi = Controls.Ui.Cartao(lista);
            Raiz.Children.Insert(Math.Min(2, Raiz.Children.Count), _cartaoApi);

            var pagina = await ApiService.MembrosAsync();
            if (pagina is null) { estado.Text = "Não foi possível ligar ao servidor."; return; }
            estado.Text = $"{pagina.Total} contas registadas";
            var papel = new Dictionary<string, string> { ["Student"] = "Aluno", ["Teacher"] = "Docente", ["InstitutionAdmin"] = "Administração" };
            foreach (var m in pagina.Items.OrderBy(m => m.Role).ThenBy(m => m.Name))
                lista.Add(Controls.Ui.Linha(
                    new VerticalStackLayout { Spacing = 0, Children = { Controls.Ui.Texto(m.Name), Controls.Ui.Discreto(m.Email) } },
                    Controls.Ui.Chip(papel.GetValueOrDefault(m.Role, m.Role))));
        }

        private void Carregar()
        {
            FiltrosLista.Children.Clear();
            foreach (var (id, nome) in new[] { (Todas, Todas) }.Concat(EscolaService.Turmas.Select(t => (t.Id, $"{t.Nome} ({InstituicaoService.AlunosNaTurma(t.Id)})"))))
            {
                var botao = new Button
                {
                    Text = nome, FontSize = 14, Padding = new Thickness(16, 8), MinimumHeightRequest = 40, CornerRadius = 20,
                    StyleClass = new[] { id == _filtro ? "SegmentoAtivo" : "SegmentoInativo" }
                };
                botao.Clicked += (_, _) => { _filtro = id; Carregar(); };
                FiltrosLista.Children.Add(botao);
            }

            var texto = PesquisaEntry.Text?.Trim() ?? string.Empty;
            var alunos = InstituicaoService.Alunos
                .Where(a => _filtro == Todas || a.TurmaId == _filtro)
                .Where(a => texto.Length == 0 || a.Nome.Contains(texto, StringComparison.OrdinalIgnoreCase) || a.Email.Contains(texto, StringComparison.OrdinalIgnoreCase))
                .OrderBy(a => a.Nome)
                .ToList();

            ContagemLabel.Text = $"{InstituicaoService.TotalAlunos} alunos inscritos · a mostrar {alunos.Count}";

            // DisciplinaItem reutilizado: Nome, Detalhe (turma e e-mail), Valor (inicial)
            _ids = new();
            var itens = alunos.Select(a =>
            {
                var chave = $"{a.Nome}|{a.Email}";
                _ids[chave] = a.Id;
                return new DisciplinaItem(a.Nome, $"{EscolaService.Turma(a.TurmaId)?.Nome} · {a.Email}", a.Nome[..1]);
            }).ToList();

            BindableLayout.SetItemsSource(AlunosLista, itens);
            VazioCard.IsVisible = itens.Count == 0;
        }

        private void OnPesquisaChanged(object? sender, TextChangedEventArgs e) => Carregar();

        private async void OnAlunoTapped(object? sender, TappedEventArgs e)
        {
            if (sender is VisualElement toque) await Animacoes.ToqueAsync(toque);
            if ((sender as BindableObject)?.BindingContext is DisciplinaItem item
                && _ids.TryGetValue($"{item.Nome}|{item.Detalhe.Split(" · ").Last()}", out var id))
                await Shell.Current.GoToAsync($"EditarAluno?id={id}");
        }

        private async void OnAdicionarClicked(object? sender, EventArgs e) =>
            await Shell.Current.GoToAsync(_filtro == Todas ? "EditarAluno" : $"EditarAluno?turma={_filtro}");
    }
}
