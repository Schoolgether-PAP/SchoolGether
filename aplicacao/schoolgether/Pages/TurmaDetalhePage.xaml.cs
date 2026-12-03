using schoolgether.Models;
using schoolgether.Services;

namespace schoolgether.Pages
{
    [QueryProperty(nameof(TurmaId), "id")]
    public partial class TurmaDetalhePage : ContentPage
    {
        public TurmaDetalhePage()
        {
            InitializeComponent();
        }

        public string TurmaId { get; set; } = string.Empty;

        protected override void OnAppearing()
        {
            base.OnAppearing();
            _ = Animacoes.EntrarAsync(Raiz);

            var turma = EscolaService.Turma(TurmaId);
            var conta = SessionService.Current;
            if (turma is null || conta is null)
                return;

            var docente = conta.Role == "docente";
            Title = turma.Nome;
            CursoLabel.Text = turma.Curso;
            TituloLabel.Text = turma.Nome;
            InfoLabel.Text = $"{turma.Ano} · {turma.AnoLetivo} · {InstituicaoService.AlunosNaTurma(turma.Id)} alunos";

            MediaCard.IsVisible = !docente;
            ObjetivosCard.IsVisible = !docente;

            if (docente)
            {
                DisciplinasTitulo.Text = "Disciplinas e materiais";
                BindableLayout.SetItemsSource(DisciplinasLista, turma.Disciplinas.Select(d =>
                {
                    var materiais = EscolaService.Materiais.Count(m => m.TurmaId == turma.Id && m.Disciplina == d.Nome && m.AnoLetivo == EscolaService.AnoLetivoAtual);
                    return new DisciplinaItem(d.Nome, EscolaService.Mostrar(d.Professor), $"{materiais} materiais");
                }).ToList());
                return;
            }

            var notas = AlunoService.Notas();
            var media = EscolaService.Media(notas.Select(n => n.Valor));
            MediaLabel.Text = media is { } v ? EscolaService.Formatar(v) : "–";
            AvaliacoesLabel.Text = $"Em {notas.Count} avaliações";

            DisciplinasTitulo.Text = "As tuas notas";
            BindableLayout.SetItemsSource(DisciplinasLista, turma.Disciplinas.Select(d =>
            {
                var das = notas.Where(n => n.Disciplina == d.Nome).ToList();
                var detalhe = das.Count > 0
                    ? $"{EscolaService.Mostrar(d.Professor)} · " + string.Join(" · ", das.Select(n => $"{n.Tipo} {EscolaService.Formatar(n.Valor)}"))
                    : $"{EscolaService.Mostrar(d.Professor)} · Sem notas ainda";
                var m = EscolaService.Media(das.Select(n => n.Valor));
                return new DisciplinaItem(d.Nome, detalhe, m is { } x ? EscolaService.Formatar(x) : "–");
            }).ToList());

            var objetivos = AlunoService.Objetivos;
            ObjetivosTitulo.Text = objetivos.Count == 0 ? "O meu progresso · sem objetivos" : $"O meu progresso · {(int)Math.Round(objetivos.Average(o => o.Progresso))}%";
            BindableLayout.SetItemsSource(ObjetivosLista, objetivos.Select(o => new ObjetivoItem(o.Titulo, o.Progresso / 100.0, $"{o.Progresso}%")).ToList());
        }

        private async void OnMateriaisClicked(object? sender, EventArgs e) => await Shell.Current.GoToAsync($"//Materiais?turma={TurmaId}");
    }
}
