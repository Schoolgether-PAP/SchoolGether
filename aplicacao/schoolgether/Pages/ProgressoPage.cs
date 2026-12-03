using Microsoft.Maui.Controls.Shapes;
using schoolgether.Controls;
using schoolgether.Services;

namespace schoolgether.Pages
{
    /// <summary>Aluno: acompanhamento do progresso académico (médias, evolução, objetivos e competências).</summary>
    public class ProgressoPage : ContentPage
    {
        private readonly VerticalStackLayout _raiz = new();

        public ProgressoPage() => Ui.Pagina("O meu progresso", _raiz, this);

        protected override void OnAppearing()
        {
            base.OnAppearing();
            Construir();
            _ = Animacoes.EntrarAsync(_raiz);
        }

        /// <summary>Todas as avaliações do aluno: notas da escola + trabalhos feitos na app + notas dadas pelo professor.</summary>
        private static List<(string Disciplina, string Tipo, double Valor, DateTime Data)> Avaliacoes() =>
            AlunoService.Notas().Select(n => (n.Disciplina, n.Tipo, n.Valor, n.Data)).ToList();

        private void Construir()
        {
            _raiz.Clear();
            var avaliacoes = Avaliacoes();
            var media = EscolaService.Media(avaliacoes.Select(a => a.Valor));

            _raiz.Add(Ui.Titulo("O meu progresso"));
            _raiz.Add(Ui.Discreto($"Ano letivo {EscolaService.AnoLetivoAtual} · {avaliacoes.Count} avaliações"));

            // resumo geral
            var primeiras = avaliacoes.Take(Math.Max(1, avaliacoes.Count / 2)).Select(a => a.Valor).ToList();
            var ultimas = avaliacoes.Skip(avaliacoes.Count / 2).Select(a => a.Valor).ToList();
            var tendencia = ultimas.Count > 0 && primeiras.Count > 0 ? ultimas.Average() - primeiras.Average() : 0;
            var numeros = new Grid { ColumnDefinitions = { new(GridLength.Star), new(GridLength.Star), new(GridLength.Star) }, ColumnSpacing = 8 };
            numeros.Add(Ui.Numero(media is null ? "–" : EscolaService.Formatar(media.Value), "média geral"), 0);
            numeros.Add(Ui.Numero(tendencia >= 0.25 ? "↗" : tendencia <= -0.25 ? "↘" : "→", tendencia >= 0.25 ? "a subir" : tendencia <= -0.25 ? "a descer" : "estável"), 1);
            numeros.Add(Ui.Numero($"{EscolaService.Entregues.Count}/{EscolaService.TrabalhosDoAluno.Length}", "trabalhos"), 2);
            _raiz.Add(numeros);

            // evolução: barras verticais por avaliação
            if (avaliacoes.Count > 0)
            {
                var grafico = new Grid { HeightRequest = 150, ColumnSpacing = 6 };
                for (var i = 0; i < avaliacoes.Count; i++)
                {
                    var a = avaliacoes[i];
                    grafico.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
                    var barra = new BoxView
                    {
                        Color = a.Valor >= 14 ? Ui.Verde : a.Valor >= 9.5 ? Color.FromArgb("#FFC107") : Ui.Vermelho,
                        CornerRadius = new CornerRadius(6, 6, 0, 0),
                        VerticalOptions = LayoutOptions.End,
                        HeightRequest = 0
                    };
                    var coluna = new Grid { RowDefinitions = { new(GridLength.Auto), new(GridLength.Star), new(GridLength.Auto) } };
                    coluna.Add(new Label { Text = EscolaService.Formatar(a.Valor), FontSize = 11, HorizontalOptions = LayoutOptions.Center }, 0, 0);
                    coluna.Add(barra, 0, 1);
                    coluna.Add(new Label { Text = a.Disciplina[..Math.Min(4, a.Disciplina.Length)], FontSize = 10, Style = Ui.Estilo("Muted"), HorizontalOptions = LayoutOptions.Center }, 0, 2);
                    grafico.Add(coluna, i, 0);
                    var altura = 100 * a.Valor / 20;
                    barra.Animate($"b{i}", v => barra.HeightRequest = v, 0, altura, 16, (uint)(500 + i * 60), Easing.CubicOut);
                }
                _raiz.Add(Ui.Cartao(new VerticalStackLayout { Spacing = 10, Children = { Ui.Subtitulo("Evolução"), Ui.Discreto("Cada barra é uma avaliação, da mais antiga para a mais recente."), grafico } }));
            }

            // por disciplina
            var disciplinas = new VerticalStackLayout { Spacing = 14, Children = { Ui.Subtitulo("Por disciplina") } };
            foreach (var g in avaliacoes.GroupBy(a => a.Disciplina).OrderByDescending(g => g.Average(a => a.Valor)))
            {
                var m = g.Average(a => a.Valor);
                var ordenadas = g.OrderBy(a => a.Data).ToList();
                var delta = ordenadas.Count > 1 ? ordenadas[^1].Valor - ordenadas[0].Valor : 0;
                var barra = new ProgressBar { Progress = 0, ProgressColor = m >= 14 ? Ui.Verde : m >= 9.5 ? Color.FromArgb("#FFC107") : Ui.Vermelho };
                disciplinas.Add(new VerticalStackLayout
                {
                    Spacing = 4,
                    Children =
                    {
                        Ui.Linha(Ui.Texto(g.Key, 16), new Label { Text = $"{EscolaService.Formatar(m)}  {(delta > 0 ? "▲" : delta < 0 ? "▼" : "")}", FontFamily = "OpenSansSemibold", TextColor = delta > 0 ? Ui.Verde : delta < 0 ? Ui.Vermelho : Ui.Cor("Heading", "TextDark") }),
                        barra,
                        Ui.Discreto(string.Join(" · ", ordenadas.Select(a => $"{a.Tipo} {EscolaService.Formatar(a.Valor)}")))
                    }
                });
                _ = barra.ProgressTo(m / 20, 700, Easing.CubicOut);
            }
            _raiz.Add(Ui.Cartao(disciplinas));

            // objetivos
            var objetivos = new VerticalStackLayout { Spacing = 12, Children = { Ui.Subtitulo("Os meus objetivos"), Ui.Discreto("Toca num objetivo para atualizar o progresso, mudar o nome ou apagá-lo.") } };
            var meusObjetivos = AlunoService.Objetivos;
            if (meusObjetivos.Count == 0) objetivos.Add(Ui.Discreto("Ainda não tens objetivos. Cria o primeiro! 🎯"));
            for (var i = 0; i < meusObjetivos.Count; i++)
            {
                var o = meusObjetivos[i];
                var indice = i;
                var barra = new ProgressBar { Progress = 0, ProgressColor = o.Progresso >= 100 ? Ui.Verde : Ui.Cor("Primary", "PrimaryDark") };
                var linha = new VerticalStackLayout { Spacing = 4, Children = { Ui.Linha(Ui.Texto((o.Progresso >= 100 ? "✅ " : "") + o.Titulo, 14), new Label { Text = $"{o.Progresso}%", FontFamily = "OpenSansSemibold" }), barra } };
                linha.GestureRecognizers.Add(new TapGestureRecognizer { Command = new Command(async () => await EditarObjetivoAsync(indice)) });
                objetivos.Add(linha);
                _ = barra.ProgressTo(o.Progresso / 100.0, 700, Easing.CubicOut);
            }
            objetivos.Add(Ui.Botao("+ Novo objetivo", NovoObjetivoAsync, contorno: true));
            _raiz.Add(Ui.Cartao(objetivos));

            // competências
            var comp = new VerticalStackLayout { Spacing = 12, Children = { Ui.Subtitulo("Competências"), Ui.Discreto("Calculadas a partir das tuas respostas, notas e hábitos de estudo.") } };
            foreach (var area in ConquistasService.Competencias().GroupBy(c => c.Area))
            {
                comp.Add(new Label { Text = area.Key.ToUpperInvariant(), FontSize = 11, CharacterSpacing = 1.2, Style = Ui.Estilo("Muted"), Margin = new Thickness(0, 6, 0, 0) });
                foreach (var c in area)
                {
                    var nivel = ConquistasService.NivelCompetencia(c.Dominio);
                    var pontos = new HorizontalStackLayout { Spacing = 4 };
                    var cheios = (int)Math.Round(c.Dominio * 5);
                    for (var i = 0; i < 5; i++)
                        pontos.Add(new Ellipse { WidthRequest = 10, HeightRequest = 10, Fill = i < cheios ? Ui.Verde : Ui.Cor("Gray100", "SoftDark") });
                    comp.Add(Ui.Linha(
                        new VerticalStackLayout { Children = { Ui.Texto(c.Nome, 15), Ui.Discreto($"{nivel} · {c.Evidencias} evidências") } },
                        pontos.Also(p => p.VerticalOptions = LayoutOptions.Center)));
                }
            }
            _raiz.Add(Ui.Cartao(comp));

            _raiz.Add(Ui.Botao("🏅 Ver conquistas e nível", () => Shell.Current.GoToAsync("Conquistas"), contorno: true));
        }

        private async Task NovoObjetivoAsync()
        {
            var titulo = await DisplayPromptAsync("Novo objetivo", "O que queres conseguir este período?", "Criar", "Cancelar", "Ex.: Média de 14 a Matemática", maxLength: 60);
            if (string.IsNullOrWhiteSpace(titulo)) return;
            var lista = AlunoService.Objetivos;
            lista.Add(new Models.Objetivo(titulo.Trim(), 0));
            AlunoService.GuardarObjetivos(lista);
            Construir();
        }

        private async Task EditarObjetivoAsync(int indice)
        {
            var lista = AlunoService.Objetivos;
            if (indice >= lista.Count) return;
            var o = lista[indice];
            const string mais = "+ 10%", menos = "− 10%", feito = "✅ Concluído", nome = "✏️ Mudar o nome", apagar = "🗑️ Apagar";
            var escolha = await DisplayActionSheetAsync($"{o.Titulo} · {o.Progresso}%", "Cancelar", apagar, mais, menos, feito, nome);
            switch (escolha)
            {
                case mais: lista[indice] = o with { Progresso = Math.Min(100, o.Progresso + 10) }; break;
                case menos: lista[indice] = o with { Progresso = Math.Max(0, o.Progresso - 10) }; break;
                case feito: lista[indice] = o with { Progresso = 100 }; break;
                case nome:
                    var novo = await DisplayPromptAsync("Mudar o nome", null, "Guardar", "Cancelar", maxLength: 60, initialValue: o.Titulo);
                    if (string.IsNullOrWhiteSpace(novo)) return;
                    lista[indice] = o with { Titulo = novo.Trim() };
                    break;
                case apagar:
                    if (!await DisplayAlertAsync("Apagar objetivo", $"Apagar «{o.Titulo}»?", "Apagar", "Cancelar")) return;
                    lista.RemoveAt(indice);
                    break;
                default: return;
            }
            AlunoService.GuardarObjetivos(lista);
            if (escolha == feito) await DisplayAlertAsync("Parabéns! 🎉", $"Conseguiste: {o.Titulo}", "Obrigado");
            Construir();
        }
    }
}
