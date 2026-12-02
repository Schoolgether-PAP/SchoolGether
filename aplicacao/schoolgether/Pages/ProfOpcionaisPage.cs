using schoolgether.Controls;
using schoolgether.Services;

namespace schoolgether.Pages
{
    /// <summary>Professor: código de acesso das suas disciplinas opcionais e quem já se juntou.</summary>
    public class ProfOpcionaisPage : ContentPage
    {
        private readonly VerticalStackLayout _raiz = new();
        private readonly VerticalStackLayout _lista = new() { Spacing = 14 };

        public ProfOpcionaisPage()
        {
            Ui.Pagina("Disciplinas opcionais", _raiz, this);
            _raiz.Add(Ui.Titulo("Disciplinas opcionais"));
            _raiz.Add(Ui.Discreto("Dá o código só aos alunos que frequentam a disciplina. Se o código for partilhado com quem não devia, gera um novo: o antigo deixa de funcionar."));
            _raiz.Add(_lista);
        }

        protected override void OnAppearing()
        {
            base.OnAppearing();
            Mostrar();
            _ = Animacoes.EntrarAsync(_lista);
        }

        private void Mostrar()
        {
            _lista.Clear();
            var minhas = TarefasService.Opcionais.Where(o => o.Professor == EscolaService.NomeDocente).ToList();
            if (minhas.Count == 0)
                _lista.Add(Ui.Discreto("Não tens disciplinas opcionais."));

            foreach (var d in minhas)
            {
                var membros = ProfessorService.Membros(d.Nome);
                var codigo = new Label { Text = d.Codigo, FontSize = 30, FontAttributes = FontAttributes.Bold, FontFamily = "OpenSansSemibold", CharacterSpacing = 4, HorizontalOptions = LayoutOptions.Center };
                var caixaCodigo = new Border
                {
                    Padding = new Thickness(16, 12),
                    StrokeThickness = 0,
                    BackgroundColor = Ui.Cor("Secondary", "SoftDark"),
                    StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 12 },
                    Content = new VerticalStackLayout { Children = { new Label { Text = "Código de acesso", Style = Ui.Estilo("Muted"), FontSize = 12, HorizontalOptions = LayoutOptions.Center }, codigo } }
                };

                var acoes = new Grid { ColumnDefinitions = { new(GridLength.Star), new(GridLength.Star) }, ColumnSpacing = 8 };
                var nome = d.Nome;
                acoes.Add(Ui.Botao("📋 Copiar", async () =>
                {
                    await Clipboard.Default.SetTextAsync(codigo.Text);
                    await Animacoes.ToqueAsync(caixaCodigo);
                    await DisplayAlertAsync("Copiado", $"Código {codigo.Text} copiado. Podes colá-lo numa mensagem para os alunos.", "OK");
                }, contorno: true), 0);
                acoes.Add(Ui.Botao("🔄 Gerar novo", async () =>
                {
                    if (!await DisplayAlertAsync("Gerar novo código", $"O código {codigo.Text} deixa de funcionar. Quem já entrou continua inscrito.", "Gerar", "Cancelar")) return;
                    codigo.Text = ProfessorService.NovoCodigo(nome);
                    await codigo.ScaleToAsync(1.25, 120);
                    await codigo.ScaleToAsync(1, 160, Easing.SpringOut);
                }, contorno: true), 1);

                var alunos = new VerticalStackLayout { Spacing = 6 };
                foreach (var m in membros)
                    alunos.Add(Ui.Texto($"✓ {m}", 14));
                if (membros.Count == 0) alunos.Add(Ui.Discreto("Ainda ninguém se juntou."));

                _lista.Add(Ui.Cartao(new VerticalStackLayout
                {
                    Spacing = 10,
                    Children =
                    {
                        Ui.Linha(Ui.Subtitulo(d.Nome), Ui.Chip($"{membros.Count} alunos")),
                        Ui.Discreto(d.Descricao),
                        caixaCodigo,
                        acoes,
                        Ui.Rotulo("Inscritos"),
                        alunos
                    }
                }));
            }
        }
    }
}
