using schoolgether.Models;
using schoolgether.Services;

namespace schoolgether.Pages
{
    public partial class PublicarLivroPage : ContentPage
    {
        private readonly BibliotecaService _servico;
        private FileResult? _capa;
        private FileResult? _ficheiro;

        public PublicarLivroPage(BibliotecaService servico)
        {
            InitializeComponent();
            _servico = servico;
            LicencaPicker.ItemsSource = BibliotecaService.Licencas;
            LicencaPicker.SelectedIndex = 0;
        }

        private async void OnEscolherCapaClicked(object? sender, EventArgs e)
        {
            _capa = await EscolherAsync("Escolher capa", FilePickerFileType.Images);
            CapaLabel.Text = _capa?.FileName ?? "Nenhuma capa escolhida";
        }

        private async void OnEscolherFicheiroClicked(object? sender, EventArgs e)
        {
            _ficheiro = await EscolherAsync("Escolher ficheiro do livro", null);
            FicheiroLabel.Text = _ficheiro?.FileName ?? "Nenhum ficheiro escolhido";
        }

        private async void OnPublicarClicked(object? sender, EventArgs e)
        {
            var titulo = TituloEntry.Text?.Trim() ?? string.Empty;
            var unidadeCurricular = UcEntry.Text?.Trim() ?? string.Empty;

            if (titulo.Length == 0 || unidadeCurricular.Length == 0)
            {
                ErroLabel.Text = "Preencha o título e a unidade curricular.";
                ErroLabel.IsVisible = true;
                SemanticScreenReader.Announce(ErroLabel.Text);
                return;
            }

            ErroLabel.IsVisible = false;
            PublicarBtn.IsEnabled = false;

            try
            {
                var autor = AutorEntry.Text?.Trim() ?? string.Empty;
                var licenca = LicencaPicker.SelectedItem as string ?? BibliotecaService.Licencas[0];

                var dados = new NovoLivro(
                    titulo,
                    autor.Length > 0 ? autor : "Autor não indicado",
                    unidadeCurricular,
                    licenca);

                await _servico.PublicarAsync(dados, _capa, _ficheiro);
                await Shell.Current.GoToAsync("..");
            }
            finally
            {
                PublicarBtn.IsEnabled = true;
            }
        }

        private static async Task<FileResult?> EscolherAsync(string titulo, FilePickerFileType? tipos)
        {
            try
            {
                return await FilePicker.Default.PickAsync(new PickOptions { PickerTitle = titulo, FileTypes = tipos });
            }
            catch (PermissionException)
            {
                return null;
            }
        }
    }
}
