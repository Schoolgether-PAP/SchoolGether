using schoolgether.Models;
using schoolgether.Services;

namespace schoolgether.Pages
{
    public partial class BibliotecaPage : ContentPage
    {
        private readonly BibliotecaService _servico;
        private bool _mostrarEstante;
        private int _pedido;

        public BibliotecaPage(BibliotecaService servico)
        {
            InitializeComponent();
            _servico = servico;
            AtualizarSeparadores();
        }

        protected override async void OnAppearing()
        {
            base.OnAppearing();
            PublicarBtn.IsVisible = SessionService.Profile?.PodePublicar ?? false;
            await CarregarAsync();
        }

        private async Task CarregarAsync()
        {
            var pedido = ++_pedido;

            IReadOnlyList<LivroItem> livros = _mostrarEstante
                ? await _servico.ListarEstanteAsync(Pesquisa.Text)
                : await _servico.ListarCatalogoAsync(Pesquisa.Text);

            if (pedido != _pedido)
                return;

            Lista.ItemsSource = livros;
            VazioLabel.Text = _mostrarEstante
                ? "A sua estante está vazia. Adicione livros a partir do catálogo."
                : "Não encontrámos livros com essa pesquisa.";
        }

        private void AtualizarSeparadores()
        {
            CatalogoBtn.StyleClass = new[] { _mostrarEstante ? "SegmentoInativo" : "SegmentoAtivo" };
            EstanteBtn.StyleClass = new[] { _mostrarEstante ? "SegmentoAtivo" : "SegmentoInativo" };
        }

        private async void OnPesquisaChanged(object? sender, TextChangedEventArgs e) => await CarregarAsync();

        private async void OnCatalogoClicked(object? sender, EventArgs e)
        {
            _mostrarEstante = false;
            AtualizarSeparadores();
            await CarregarAsync();
        }

        private async void OnEstanteSeparadorClicked(object? sender, EventArgs e)
        {
            _mostrarEstante = true;
            AtualizarSeparadores();
            await CarregarAsync();
        }

        private async void OnEstanteClicked(object? sender, EventArgs e)
        {
            if (sender is not Button { BindingContext: LivroItem livro })
                return;

            if (livro.NaEstante)
                await _servico.RemoverDaEstanteAsync(livro.Id);
            else
                await _servico.AdicionarAEstanteAsync(livro.Id);

            livro.NaEstante = !livro.NaEstante;
            SemanticScreenReader.Announce(livro.NaEstante ? "Adicionado à estante" : "Removido da estante");

            if (_mostrarEstante && !livro.NaEstante)
                await CarregarAsync();
        }

        private async void OnLivroTapped(object? sender, TappedEventArgs e)
        {
            if ((sender as BindableObject)?.BindingContext is not LivroItem livro) return;
            if (sender is VisualElement toque) await Animacoes.ToqueAsync(toque);

            if (livro.TemManual)
                await Shell.Current.GoToAsync($"Manual?titulo={Uri.EscapeDataString(livro.Titulo)}");
            else if (livro.Livro.CaminhoFicheiro is { } f && File.Exists(f))
                await Launcher.Default.OpenAsync(new OpenFileRequest(livro.Titulo, new ReadOnlyFile(f)));
            else
                await DisplayAlertAsync(livro.Titulo, "Este livro ainda não tem conteúdo para ler na app.", "OK");
        }

        private async void OnPublicarClicked(object? sender, EventArgs e) => await Shell.Current.GoToAsync("PublicarLivro");
    }
}
