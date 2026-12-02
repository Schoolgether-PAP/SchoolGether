using schoolgether.Models;
using schoolgether.Services;

namespace schoolgether.Pages
{
    public partial class TurmasEscolaPage : ContentPage
    {
        public TurmasEscolaPage()
        {
            InitializeComponent();
        }

        protected override void OnAppearing()
        {
            base.OnAppearing();
            Header.Atualizar();
            Carregar();
            _ = Animacoes.EntrarAsync(Raiz);
        }

        private void Carregar()
        {
            var turmas = EscolaService.Turmas;
            ResumoLabel.Text = $"{turmas.Length} turmas · {InstituicaoService.TotalAlunos} alunos · ano letivo {EscolaService.AnoLetivoAtual}";

            BindableLayout.SetItemsSource(TurmasLista, turmas.Select(t =>
            {
                var professores = InstituicaoService.ProfessoresDa(t.Id).Select(p => $"{p.Nome} · {p.Disciplina}").ToArray();
                var materiais = EscolaService.Materiais.Count(m => m.TurmaId == t.Id && m.Publicado && m.AnoLetivo == EscolaService.AnoLetivoAtual);
                return new TurmaItem(t.Id, t.Curso, t.Nome, $"{t.Ano} · {InstituicaoService.AlunosNaTurma(t.Id)} alunos · {materiais} materiais publicados",
                    professores.Length == 0 ? new[] { "Sem professores" } : professores);
            }).ToList());
        }

        private async void OnAlunosClicked(object? sender, EventArgs e)
        {
            if ((sender as BindableObject)?.BindingContext is TurmaItem turma)
                await Shell.Current.GoToAsync($"//Alunos?turma={turma.Id}");
        }

        // Escolhe um professor e junta-o a esta turma
        private async void OnAtribuirClicked(object? sender, EventArgs e)
        {
            if ((sender as BindableObject)?.BindingContext is not TurmaItem turma)
                return;

            var livres = InstituicaoService.Professores.Where(p => !p.TurmaIds.Contains(turma.Id)).OrderBy(p => p.Nome).ToList();
            if (livres.Count == 0)
            {
                await DisplayAlertAsync(turma.Nome, "Todos os professores já estão nesta turma.", "OK");
                return;
            }

            var escolha = await DisplayActionSheetAsync($"Atribuir professor à {turma.Nome}", "Cancelar", null, livres.Select(p => $"{p.Nome} · {p.Disciplina}").ToArray());
            var professor = livres.FirstOrDefault(p => $"{p.Nome} · {p.Disciplina}" == escolha);
            if (professor is null)
                return;

            professor.TurmaIds.Add(turma.Id);
            InstituicaoService.Guardar(professor);
            Carregar();
        }
    }
}
