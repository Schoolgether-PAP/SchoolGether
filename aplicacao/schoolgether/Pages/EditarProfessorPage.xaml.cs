using System.Text.RegularExpressions;
using schoolgether.Services;

namespace schoolgether.Pages
{
    [QueryProperty(nameof(ProfessorId), "id")]
    public partial class EditarProfessorPage : ContentPage
    {
        private static readonly Regex EmailValido = new(@"^[^\s@]+@[^\s@]+\.[^\s@]+$", RegexOptions.Compiled);
        private readonly Dictionary<string, CheckBox> _turmas = new();

        public EditarProfessorPage()
        {
            InitializeComponent();

            foreach (var turma in EscolaService.Turmas)
            {
                var caixa = new CheckBox { VerticalOptions = LayoutOptions.Center };
                var linha = new Grid { ColumnDefinitions = { new ColumnDefinition(GridLength.Auto), new ColumnDefinition(GridLength.Star) }, ColumnSpacing = 8 };
                linha.Add(caixa, 0);
                linha.Add(new VerticalStackLayout
                {
                    VerticalOptions = LayoutOptions.Center,
                    Children =
                    {
                        new Label { Text = turma.Nome, FontFamily = "OpenSansSemibold", FontAttributes = FontAttributes.Bold, FontSize = 16 },
                        new Label { Text = $"{turma.Ano} · {InstituicaoService.AlunosNaTurma(turma.Id)} alunos", Style = (Style)Application.Current!.Resources["Muted"], FontSize = 13 }
                    }
                }, 1);
                linha.GestureRecognizers.Add(new TapGestureRecognizer { Command = new Command(() => caixa.IsChecked = !caixa.IsChecked) });
                _turmas[turma.Id] = caixa;
                TurmasLista.Add(linha);
            }
        }

        public string ProfessorId { get; set; } = string.Empty;

        private int Numero => int.TryParse(ProfessorId, out var id) ? id : 0;

        protected override void OnAppearing()
        {
            base.OnAppearing();

            var p = InstituicaoService.Professor(Numero);
            Title = p is null ? "Adicionar professor" : "Editar professor";
            RemoverBtn.IsVisible = p is not null;
            GuardarBtn.Text = p is null ? "Adicionar professor" : "Guardar alterações";

            if (p is null)
                return;

            NomeEntry.Text = p.Nome;
            EmailEntry.Text = p.Email;
            DisciplinaEntry.Text = p.Disciplina;
            foreach (var (id, caixa) in _turmas)
                caixa.IsChecked = p.TurmaIds.Contains(id);
        }

        private async void OnGuardarClicked(object? sender, EventArgs e)
        {
            var nome = NomeEntry.Text?.Trim() ?? string.Empty;
            var email = EmailEntry.Text?.Trim() ?? string.Empty;
            var disciplina = DisciplinaEntry.Text?.Trim() ?? string.Empty;

            string? erro = nome.Length == 0 ? "Indica o nome do professor."
                : !EmailValido.IsMatch(email) ? "Indica um e-mail válido."
                : InstituicaoService.EmailEmUso(email, Numero) ? "Já existe um professor com este e-mail."
                : disciplina.Length == 0 ? "Indica a disciplina."
                : Numero == 0 && InstituicaoService.ContasUsadas >= InstituicaoService.LimiteContas ? "O plano chegou ao limite de contas."
                : null;

            ErroLabel.Text = erro ?? string.Empty;
            ErroLabel.IsVisible = erro is not null;
            if (erro is not null)
            {
                SemanticScreenReader.Announce(erro);
                return;
            }

            var professor = InstituicaoService.Professor(Numero) ?? new Professor();
            professor.Nome = nome;
            professor.Email = email.ToLowerInvariant();
            professor.Disciplina = disciplina;
            professor.TurmaIds = _turmas.Where(t => t.Value.IsChecked).Select(t => t.Key).ToList();
            InstituicaoService.Guardar(professor);

            await Shell.Current.GoToAsync("..");
        }

        private async void OnRemoverClicked(object? sender, EventArgs e)
        {
            if (InstituicaoService.Professor(Numero) is not { } p)
                return;

            if (await DisplayAlertAsync("Remover professor", $"Remover {p.Nome}? Deixa de ter acesso às turmas.", "Remover", "Cancelar"))
            {
                InstituicaoService.Remover(p.Id);
                await Shell.Current.GoToAsync("..");
            }
        }
    }
}
