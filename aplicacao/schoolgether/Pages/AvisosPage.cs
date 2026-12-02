using schoolgether.Controls;
using schoolgether.Services;

namespace schoolgether.Pages
{
    /// <summary>Professor ou instituição: escrever avisos que os alunos veem na página das turmas.</summary>
    public class AvisosPage : ContentPage
    {
        private readonly VerticalStackLayout _raiz = new();
        private readonly Editor _texto = new() { Placeholder = "Ex.: Amanhã a aula começa às 9h30.", AutoSize = EditorAutoSizeOption.TextChanges, MinimumHeightRequest = 90, MaxLength = 280 };
        private readonly Label _contador = Ui.Discreto("0/280");
        private readonly VerticalStackLayout _lista = new() { Spacing = 0 };

        public AvisosPage()
        {
            Ui.Pagina("Avisos", _raiz, this);
            _raiz.Add(Ui.Titulo("Avisos"));
            _raiz.Add(Ui.Discreto("O que escreves aqui aparece aos alunos em \"Avisos da escola\"."));
            _raiz.Add(Ui.Campo(_texto));
            _contador.HorizontalOptions = LayoutOptions.End;
            _raiz.Add(_contador);
            _texto.TextChanged += (_, e) => _contador.Text = $"{e.NewTextValue?.Length ?? 0}/280";
            _raiz.Add(Ui.Botao("📢 Publicar aviso", PublicarAsync));
            _raiz.Add(Ui.Subtitulo("Avisos publicados"));
            _raiz.Add(Ui.Cartao(_lista));
        }

        protected override void OnAppearing()
        {
            base.OnAppearing();
            Mostrar();
        }

        private void Mostrar()
        {
            _lista.Clear();
            var meus = ProfessorService.AvisosPublicados;
            foreach (var a in EscolaService.Avisos.OrderByDescending(a => a.Quando))
            {
                var aviso = a;
                var texto = new VerticalStackLayout { Spacing = 2, Children = { Ui.Texto(a.Texto), Ui.Discreto(InstituicaoService.QuandoTexto(a.Quando)) } };
                View direita = new Label();
                if (meus.Contains(a))
                {
                    var apagar = new Button { Text = "Apagar", FontSize = 13, Padding = new Thickness(12, 2), MinimumHeightRequest = 34, StyleClass = new[] { "Contorno" } };
                    apagar.Clicked += async (_, _) =>
                    {
                        if (!await DisplayAlertAsync("Apagar aviso", "Os alunos deixam de o ver.", "Apagar", "Cancelar")) return;
                        ProfessorService.ApagarAviso(aviso);
                        Mostrar();
                    };
                    direita = apagar;
                }
                var linha = Ui.Linha(texto, direita);
                linha.Padding = new Thickness(0, 10);
                _lista.Add(linha);
            }
        }

        private async Task PublicarAsync()
        {
            var texto = _texto.Text?.Trim();
            if (string.IsNullOrEmpty(texto)) { await DisplayAlertAsync("Aviso vazio", "Escreve o aviso primeiro.", "OK"); return; }
            if (!await DisplayAlertAsync("Publicar aviso", $"Todos os alunos vão ver:\n\n\"{texto}\"", "Publicar", "Cancelar")) return;
            ProfessorService.PublicarAviso(texto, SessionService.Current?.Nome ?? "Escola");
            _texto.Text = string.Empty;
            Mostrar();
        }
    }
}
