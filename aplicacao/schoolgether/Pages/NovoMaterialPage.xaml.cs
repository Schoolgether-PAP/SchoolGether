using schoolgether.Models;
using schoolgether.Services;

namespace schoolgether.Pages
{
    public partial class NovoMaterialPage : ContentPage
    {
        private readonly List<(string TurmaId, string Disciplina)> _destinos;

        public NovoMaterialPage()
        {
            InitializeComponent();

            _destinos = EscolaService.Turmas
                .SelectMany(t => t.Disciplinas.Where(d => d.Professor == EscolaService.NomeDocente).Select(d => (t.Id, d.Nome)))
                .ToList();
            DestinoPicker.ItemsSource = _destinos.Select(d => $"{EscolaService.Turma(d.TurmaId)?.Nome} · {d.Disciplina}").ToList();
            DestinoPicker.SelectedIndex = 0;
        }

        private async void OnGuardarClicked(object? sender, EventArgs e)
        {
            var titulo = TituloEntry.Text?.Trim() ?? string.Empty;
            var ligacao = LigacaoEntry.Text?.Trim() ?? string.Empty;

            string? erro = null;
            if (titulo.Length == 0)
                erro = "Indica o título do material.";
            else if (ligacao.Length > 0 && !(Uri.TryCreate(ligacao, UriKind.Absolute, out var uri) && uri.Scheme is "http" or "https"))
                erro = "A ligação tem de começar por http:// ou https://.";

            ErroLabel.Text = erro ?? string.Empty;
            ErroLabel.IsVisible = erro is not null;
            if (erro is not null)
            {
                SemanticScreenReader.Announce(erro);
                return;
            }

            var destino = _destinos[Math.Max(0, DestinoPicker.SelectedIndex)];
            EscolaService.Adicionar(new MaterialEscolar
            {
                TurmaId = destino.TurmaId,
                Disciplina = destino.Disciplina,
                Titulo = titulo,
                Descricao = DescricaoEditor.Text?.Trim() ?? string.Empty,
                Ligacao = ligacao.Length > 0 ? ligacao : null,
                Publicado = PublicarSwitch.IsToggled
            });

            await Shell.Current.GoToAsync("..");
        }
    }
}
