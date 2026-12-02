using System.Text.RegularExpressions;
using schoolgether.Services;

namespace schoolgether.Pages
{
    [QueryProperty(nameof(AlunoId), "id")]
    [QueryProperty(nameof(TurmaInicial), "turma")]
    public partial class EditarAlunoPage : ContentPage
    {
        private static readonly Regex EmailValido = new(@"^[^\s@]+@[^\s@]+\.[^\s@]+$", RegexOptions.Compiled);

        public EditarAlunoPage()
        {
            InitializeComponent();
            TurmaPicker.ItemsSource = EscolaService.Turmas.Select(t => $"{t.Nome} · {t.Ano}").ToList();
            TurmaPicker.SelectedIndex = 0;
        }

        public string AlunoId { get; set; } = string.Empty;

        public string TurmaInicial { get; set; } = string.Empty;

        private int Numero => int.TryParse(AlunoId, out var id) ? id : 0;

        protected override void OnAppearing()
        {
            base.OnAppearing();

            var a = InstituicaoService.Aluno(Numero);
            Title = a is null ? "Inscrever aluno" : "Aluno";
            GuardarBtn.Text = a is null ? "Inscrever aluno" : "Guardar alterações";
            RemoverBtn.IsVisible = a is not null;
            InfoCard.IsVisible = a is not null;

            var turmaId = a?.TurmaId ?? TurmaInicial;
            var indice = Array.FindIndex(EscolaService.Turmas, t => t.Id == turmaId);
            TurmaPicker.SelectedIndex = Math.Max(0, indice);

            if (a is null)
                return;

            InfoNome.Text = a.Nome;
            InfoDesde.Text = $"Inscrito desde {a.Desde.ToString("d 'de' MMMM 'de' yyyy", EscolaService.Pt)}";
            NomeEntry.Text = a.Nome;
            EmailEntry.Text = a.Email;
        }

        private async void OnGuardarClicked(object? sender, EventArgs e)
        {
            var nome = NomeEntry.Text?.Trim() ?? string.Empty;
            var email = EmailEntry.Text?.Trim() ?? string.Empty;

            string? erro = nome.Length == 0 ? "Indica o nome do aluno."
                : !EmailValido.IsMatch(email) ? "Indica um e-mail válido."
                : InstituicaoService.EmailAlunoEmUso(email, Numero) ? "Já existe um aluno com este e-mail."
                : Numero == 0 && InstituicaoService.ContasUsadas >= InstituicaoService.LimiteContas ? "O plano chegou ao limite de contas."
                : null;

            ErroLabel.Text = erro ?? string.Empty;
            ErroLabel.IsVisible = erro is not null;
            if (erro is not null)
            {
                SemanticScreenReader.Announce(erro);
                return;
            }

            var aluno = InstituicaoService.Aluno(Numero) ?? new Aluno();
            var anterior = aluno.Id == 0 ? null : aluno.TurmaId;
            aluno.Nome = nome;
            aluno.Email = email.ToLowerInvariant();
            aluno.TurmaId = EscolaService.Turmas[Math.Max(0, TurmaPicker.SelectedIndex)].Id;
            InstituicaoService.GuardarAluno(aluno, anterior);

            await Shell.Current.GoToAsync("..");
        }

        private async void OnRemoverClicked(object? sender, EventArgs e)
        {
            if (InstituicaoService.Aluno(Numero) is not { } a)
                return;

            if (await DisplayAlertAsync("Remover aluno", $"Remover {a.Nome} da escola? Deixa de ter acesso à app.", "Remover", "Cancelar"))
            {
                InstituicaoService.RemoverAluno(a.Id);
                await Shell.Current.GoToAsync("..");
            }
        }
    }
}
