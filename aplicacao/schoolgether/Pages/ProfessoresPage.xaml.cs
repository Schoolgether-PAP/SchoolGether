using schoolgether.Models;
using schoolgether.Services;

namespace schoolgether.Pages
{
    public partial class ProfessoresPage : ContentPage
    {
        public ProfessoresPage()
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
            var texto = PesquisaEntry.Text?.Trim() ?? string.Empty;
            var todos = InstituicaoService.Professores;
            ContagemLabel.Text = $"{todos.Count} professores · {todos.Count(p => p.TurmaIds.Count == 0)} sem turma";

            // TurmaItem é reutilizado: Curso = disciplina, Detalhe = e-mail, Disciplinas = turmas
            var itens = todos
                .Where(p => texto.Length == 0
                    || p.Nome.Contains(texto, StringComparison.OrdinalIgnoreCase)
                    || p.Email.Contains(texto, StringComparison.OrdinalIgnoreCase)
                    || p.Disciplina.Contains(texto, StringComparison.OrdinalIgnoreCase))
                .OrderBy(p => p.Nome)
                .Select(p => new TurmaItem(
                    p.Id.ToString(),
                    p.Disciplina,
                    p.Nome,
                    p.Email,
                    p.TurmaIds.Count == 0
                        ? new[] { "Sem turma" }
                        : p.TurmaIds.Select(id => EscolaService.Turma(id)?.Nome ?? id).ToArray()))
                .ToList();

            BindableLayout.SetItemsSource(ProfessoresLista, itens);
            VazioCard.IsVisible = itens.Count == 0;
        }

        private void OnPesquisaChanged(object? sender, TextChangedEventArgs e) => Carregar();

        private async void Editar(object? sender)
        {
            if ((sender as BindableObject)?.BindingContext is TurmaItem item)
                await Shell.Current.GoToAsync($"EditarProfessor?id={item.Id}");
        }

        private void OnEditarTapped(object? sender, TappedEventArgs e) => Editar(sender);

        private void OnEditarClicked(object? sender, EventArgs e) => Editar(sender);

        private async void OnAdicionarClicked(object? sender, EventArgs e) => await Shell.Current.GoToAsync("EditarProfessor");
    }
}
