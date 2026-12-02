using schoolgether.Services;

namespace schoolgether.Pages
{
    public partial class AdicionarDisciplinaPage : ContentPage
    {
        public AdicionarDisciplinaPage()
        {
            InitializeComponent();
            DisciplinaPicker.ItemsSource = TarefasService.Opcionais.Select(o => $"{o.Nome} · {o.Professor}").ToList();
            DisciplinaPicker.SelectedIndex = 0;
        }

        protected override void OnAppearing()
        {
            base.OnAppearing();
            Mostrar();
            _ = Animacoes.EntrarAsync(Raiz);
        }

        private DisciplinaOpcional Escolhida => TarefasService.Opcionais[Math.Max(0, DisciplinaPicker.SelectedIndex)];

        private void OnDisciplinaChanged(object? sender, EventArgs e) => DescricaoLabel.Text = Escolhida.Descricao;

        private void Mostrar()
        {
            DescricaoLabel.Text = Escolhida.Descricao;
            while (MinhasLista.Children.Count > 1)
                MinhasLista.Children.RemoveAt(1);

            var extras = TarefasService.Extras;
            MinhasCard.IsVisible = extras.Count > 0;
            foreach (var nome in extras)
            {
                var linha = new Grid { ColumnDefinitions = { new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto) } };
                linha.Add(new Label { Text = $"✓ {nome}", FontSize = 16, VerticalOptions = LayoutOptions.Center }, 0);
                var sair = new Button { Text = "Sair", FontSize = 13, Padding = new Thickness(14, 4), MinimumHeightRequest = 36, StyleClass = new[] { "Contorno" } };
                sair.Clicked += async (_, _) =>
                {
                    if (await DisplayAlertAsync("Sair da disciplina", $"Deixar de frequentar {nome}?", "Sair", "Cancelar"))
                    {
                        TarefasService.RemoverExtra(nome);
                        InstituicaoService.Registar("Alunos", $"{SessionService.Current?.Nome} saiu de {nome}");
                        Mostrar();
                    }
                };
                linha.Add(sair, 1);
                MinhasLista.Add(linha);
            }
        }

        private async void OnAdicionarClicked(object? sender, EventArgs e)
        {
            var d = Escolhida;
            var codigo = CodigoEntry.Text?.Trim().ToUpperInvariant() ?? string.Empty;

            string? erro = TarefasService.Extras.Contains(d.Nome) ? $"Já frequentas {d.Nome}."
                : codigo.Length == 0 ? "Escreve o código de acesso."
                : codigo != d.Codigo ? "Código inválido. Confirma com o professor."
                : null;

            ErroLabel.Text = erro ?? string.Empty;
            ErroLabel.IsVisible = erro is not null;
            if (erro is not null)
            {
                SemanticScreenReader.Announce(erro);
                return;
            }

            // confirmação de que o aluno frequenta mesmo esta disciplina
            if (!await DisplayAlertAsync("Confirmar inscrição", $"Confirmas que frequentas {d.Nome} com {d.Professor}?\n\n{d.Descricao}", "Sim, frequento", "Cancelar"))
                return;

            TarefasService.AdicionarExtra(d.Nome);
            InstituicaoService.Registar("Alunos", $"{SessionService.Current?.Nome} juntou-se a {d.Nome} com código de acesso");
            CodigoEntry.Text = string.Empty;
            await DisplayAlertAsync("Disciplina adicionada", $"{d.Nome} já aparece nas tuas turmas.", "OK");
            Mostrar();
        }
    }
}
