using schoolgether.Controls;
using schoolgether.Models;
using schoolgether.Services;

namespace schoolgether.Pages
{
    /// <summary>Professor ou instituição: escrever avisos para todas as turmas ou só para uma.</summary>
    [QueryProperty(nameof(TurmaInicial), "turma")]
    public class AvisosPage : ContentPage
    {
        private const string Todas = "Todas as turmas";

        private readonly VerticalStackLayout _raiz = new();
        private readonly Editor _texto = new() { Placeholder = "Ex.: Amanhã a aula começa às 9h30.", AutoSize = EditorAutoSizeOption.TextChanges, MinimumHeightRequest = 90, MaxLength = 280 };
        private readonly Label _contador = Ui.Discreto("0/280");
        private readonly Picker _destino = new() { Title = "Para quem" };
        private readonly VerticalStackLayout _lista = new() { Spacing = 0 };
        private readonly List<Turma> _turmas;

        public string TurmaInicial { get; set; } = string.Empty;

        public AvisosPage()
        {
            Ui.Pagina("Avisos", _raiz, this);
            var conta = SessionService.Current;
            _turmas = conta?.Role == "docente" ? EscolaService.TurmasDe(conta).ToList() : EscolaService.Turmas.ToList();
            _destino.ItemsSource = new[] { Todas }.Concat(_turmas.Select(t => t.Nome)).ToList();
            _destino.SelectedIndex = 0;

            _raiz.Add(Ui.Titulo("Avisos"));
            _raiz.Add(Ui.Discreto("O que escreves aqui aparece aos alunos em \"Avisos da escola\". Podes enviar para todas as turmas ou só para uma."));
            _raiz.Add(Ui.Rotulo("Para quem"));
            _raiz.Add(Ui.Campo(_destino));
            _raiz.Add(Ui.Rotulo("Aviso"));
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
            var i = _turmas.FindIndex(t => t.Id == TurmaInicial);
            if (i >= 0) _destino.SelectedIndex = i + 1;
            Mostrar();
        }

        private Turma? Destino => _destino.SelectedIndex > 0 ? _turmas[_destino.SelectedIndex - 1] : null;

        private void Mostrar()
        {
            _lista.Clear();
            var meus = ProfessorService.AvisosPublicados;
            foreach (var a in EscolaService.Avisos.OrderByDescending(a => a.Quando))
            {
                var aviso = a;
                var para = a.Turma is null ? "Todas as turmas" : EscolaService.Turma(a.Turma)?.Nome ?? $"Turma {a.Turma}";
                var detalhe = $"{InstituicaoService.QuandoTexto(a.Quando)} · {para}{(a.Autor is { Length: > 0 } autor ? $" · {autor}" : "")}";
                var texto = new VerticalStackLayout { Spacing = 2, Children = { Ui.Texto(a.Texto), Ui.Discreto(detalhe) } };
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
            var turma = Destino;
            var quem = turma is null ? "Todos os alunos" : $"Os alunos da {turma.Nome}";
            if (!await DisplayAlertAsync("Publicar aviso", $"{quem} vão ver:\n\n\"{texto}\"", "Publicar", "Cancelar")) return;
            var autor = SessionService.Current is { Role: "docente" } ? EscolaService.NomeDocenteAtual : SessionService.Current?.Nome ?? "Escola";
            ProfessorService.PublicarAviso(texto, autor, turma?.Id);
            _texto.Text = string.Empty;
            Mostrar();
        }
    }
}
