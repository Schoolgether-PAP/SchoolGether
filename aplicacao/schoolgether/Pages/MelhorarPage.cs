using schoolgether.Controls;
using schoolgether.Services;

namespace schoolgether.Pages
{
    /// <summary>«Onde posso melhorar»: analisa notas, trabalhos, competências e leituras do aluno e sugere o que fazer.</summary>
    public class MelhorarPage : ContentPage
    {
        private readonly VerticalStackLayout _raiz = new();

        private record Disc(string Nome, double Media, int Avaliacoes);

        public MelhorarPage()
        {
            Ui.Pagina("Onde posso melhorar", _raiz, this);
        }

        protected override void OnAppearing()
        {
            base.OnAppearing();
            Mostrar();
            _ = Animacoes.EntrarAsync(_raiz);
        }

        private static Color CorDe(double media) => media switch
        {
            < 10 => Color.FromArgb("#C0392B"),
            < 14 => Color.FromArgb("#E0A100"),
            _ => Color.FromArgb("#63903B")
        };

        private void Mostrar()
        {
            _raiz.Clear();
            _raiz.Add(Ui.Titulo("Onde posso melhorar 🎯"));
            _raiz.Add(Ui.Discreto("Uma análise das tuas notas, trabalhos e estudo, com sugestões concretas para subires."));

            // ---- médias por disciplina (notas + trabalhos feitos na app) ----
            var notasApp = TarefasService.Submissoes
                .Select(s => (Disciplina: EscolaService.Trabalhos.FirstOrDefault(t => t.Id == s.TrabalhoId)?.Disciplina, Valor: TarefasService.Nota(s)))
                .Where(x => x.Disciplina is not null)
                .Select(x => (x.Disciplina!, x.Valor));
            var disciplinas = EscolaService.Notas.Select(n => (n.Disciplina, n.Valor)).Concat(notasApp)
                .GroupBy(x => x.Item1)
                .Select(g => new Disc(g.Key, g.Average(x => x.Item2), g.Count()))
                .OrderBy(d => d.Media)
                .ToList();

            var geral = disciplinas.Count > 0 ? disciplinas.Average(d => d.Media) : (double?)null;
            var fraca = disciplinas.FirstOrDefault();
            var forte = disciplinas.LastOrDefault();

            // ---- trabalhos ----
            var trabalhos = EscolaService.TrabalhosDoAluno;
            var entregues = EscolaService.Entregues;
            var pendentes = trabalhos.Where(t => !entregues.Contains(t.Id) && TarefasService.SubmissaoDe(t.Id) is null).ToList();
            var atrasados = pendentes.Where(t => t.Entrega is { } d && d.Date < DateTime.Today).ToList();
            var urgentes = pendentes.Where(t => EscolaService.Prazo(t.Entrega).Urgente).ToList();

            // ---- competências fracas ----
            var competencias = ConquistasService.Competencias().Where(c => c.Dominio < 0.65).OrderBy(c => c.Dominio).Take(4).ToList();

            // ---- cartão de resumo ----
            var resumo = new VerticalStackLayout { Spacing = 6 };
            resumo.Add(new Label { Text = "A TUA SITUAÇÃO", FontSize = 12, CharacterSpacing = 1, TextColor = Color.FromArgb("#D9C7EB"), FontFamily = "OpenSansSemibold" });
            resumo.Add(new Label { Text = geral is { } g ? $"Média {EscolaService.Formatar(g)}" : "Ainda sem notas", FontSize = 30, FontAttributes = FontAttributes.Bold, FontFamily = "OpenSansSemibold", TextColor = Colors.White });
            if (forte is not null) resumo.Add(new Label { Text = $"💪 Ponto forte: {forte.Nome} ({EscolaService.Formatar(forte.Media)})", FontSize = 15, TextColor = Color.FromArgb("#F1E9F8") });
            if (fraca is not null && fraca != forte) resumo.Add(new Label { Text = $"🎯 A melhorar: {fraca.Nome} ({EscolaService.Formatar(fraca.Media)})", FontSize = 15, TextColor = Color.FromArgb("#F1E9F8") });
            resumo.Add(new Label { Text = $"📝 {pendentes.Count} trabalho(s) por entregar{(atrasados.Count > 0 ? $" · {atrasados.Count} atrasado(s)" : "")}", FontSize = 15, TextColor = Color.FromArgb("#F1E9F8") });
            _raiz.Add(new Border
            {
                Padding = new Thickness(22, 22),
                StrokeThickness = 0,
                Background = new LinearGradientBrush(new GradientStopCollection
                {
                    new GradientStop(Color.FromArgb("#503465"), 0),
                    new GradientStop(Color.FromArgb("#9475B5"), 1)
                }, new Point(0, 0), new Point(1, 1)),
                Content = resumo
            });

            // ---- plano da semana ----
            var plano = new List<string>();
            if (atrasados.Count > 0) plano.Add($"Entregar já «{atrasados[0].Titulo}» ({atrasados[0].Disciplina}) — está fora do prazo.");
            else if (urgentes.Count > 0) plano.Add($"Acabar «{urgentes[0].Titulo}» ({urgentes[0].Disciplina}) — {EscolaService.Prazo(urgentes[0].Entrega).Texto.ToLowerInvariant()}.");
            if (fraca is not null && fraca.Media < 14) plano.Add($"Rever {fraca.Nome} 20 minutos por dia, começando pelo manual da Biblioteca.");
            if (competencias.FirstOrDefault() is { } c0) plano.Add($"Praticar «{c0.Nome}» — é a competência com menos domínio ({c0.Dominio:P0}).");
            if (ConquistasService.SequenciaAtual < 3) plano.Add("Abrir a app todos os dias: estudar um pouco todos os dias rende mais do que muito de uma vez.");
            if (plano.Count == 0) plano.Add("Estás a ir muito bem! Mantém o ritmo e ajuda um colega — explicar também é aprender. 🌟");

            var planoLista = new VerticalStackLayout { Spacing = 10 };
            planoLista.Add(Ui.Subtitulo("🗓️ O teu plano para esta semana"));
            for (var i = 0; i < plano.Count; i++)
            {
                var linha = new Grid { ColumnDefinitions = { new(GridLength.Auto), new(GridLength.Star) }, ColumnSpacing = 12 };
                linha.Add(new Border
                {
                    WidthRequest = 28, HeightRequest = 28, Padding = 0, Shadow = null, StrokeThickness = 0,
                    StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 14 },
                    BackgroundColor = Ui.Cor("Secondary", "SoftDark"), VerticalOptions = LayoutOptions.Start,
                    Content = new Label { Text = $"{i + 1}", FontAttributes = FontAttributes.Bold, HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Center }
                }, 0);
                linha.Add(Ui.Texto(plano[i]), 1);
                planoLista.Add(linha);
            }
            _raiz.Add(Ui.Cartao(planoLista));

            // ---- disciplinas ----
            var discLista = new VerticalStackLayout { Spacing = 14 };
            discLista.Add(Ui.Subtitulo("📊 Disciplinas, da mais fraca à mais forte"));
            if (disciplinas.Count == 0) discLista.Add(Ui.Discreto("Ainda não há notas para analisar."));
            foreach (var d in disciplinas)
            {
                var bloco = new VerticalStackLayout { Spacing = 4 };
                bloco.Add(Ui.Linha(new Label { Text = d.Nome, FontSize = 16, FontFamily = "OpenSansSemibold", FontAttributes = FontAttributes.Bold },
                    new Label { Text = EscolaService.Formatar(d.Media), FontSize = 16, FontAttributes = FontAttributes.Bold, TextColor = CorDe(d.Media) }));
                var barra = new ProgressBar { Progress = 0, ProgressColor = CorDe(d.Media) };
                _ = barra.ProgressTo(d.Media / 20, 700, Easing.CubicOut);
                bloco.Add(barra);
                bloco.Add(Ui.Discreto(d.Media switch
                {
                    < 10 => $"⚠️ Abaixo de positiva. Fala com o professor e revê a matéria base. ({d.Avaliacoes} avaliações)",
                    < 14 => $"Está positiva, mas há margem: mais exercícios fazem subir. ({d.Avaliacoes} avaliações)",
                    < 17 => $"Bom trabalho! Para chegar ao 17+, aposta nos detalhes. ({d.Avaliacoes} avaliações)",
                    _ => $"Excelente! É um dos teus pontos fortes. ({d.Avaliacoes} avaliações)"
                }));

                if (d.Media < 16 && ManuaisService.Todos.FirstOrDefault(m => m.Disciplina == d.Nome) is { } manual)
                {
                    var prog = ManuaisService.Progresso(manual);
                    var b = Ui.Botao(prog >= 1 ? $"📖 Rever «{manual.Titulo}»" : $"📖 Estudar no manual ({prog:P0} lido)",
                        () => Shell.Current.GoToAsync($"Manual?titulo={Uri.EscapeDataString(manual.Titulo)}"), contorno: true);
                    b.FontSize = 14;
                    b.Margin = new Thickness(0, 4, 0, 0);
                    bloco.Add(b);
                }
                discLista.Add(bloco);
            }
            _raiz.Add(Ui.Cartao(discLista));

            // ---- competências ----
            if (competencias.Count > 0)
            {
                var compLista = new VerticalStackLayout { Spacing = 12 };
                compLista.Add(Ui.Subtitulo("🧠 Competências a trabalhar"));
                foreach (var c in competencias)
                {
                    compLista.Add(Ui.Linha(
                        new VerticalStackLayout { Spacing = 0, Children = { Ui.Texto(c.Nome), Ui.Discreto($"{c.Area} · {c.Evidencias} evidência(s)") } },
                        Ui.Chip($"{ConquistasService.NivelCompetencia(c.Dominio)} · {c.Dominio:P0}")));
                }
                compLista.Add(Ui.Botao("Ver todas as competências", () => Shell.Current.GoToAsync("Conquistas"), contorno: true));
                _raiz.Add(Ui.Cartao(compLista));
            }

            // ---- organização ----
            var org = new VerticalStackLayout { Spacing = 10 };
            org.Add(Ui.Subtitulo("⏰ Organização"));
            org.Add(Ui.Texto(pendentes.Count == 0
                ? "Tens tudo entregue. Excelente organização! ✅"
                : $"Tens {pendentes.Count} trabalho(s) por entregar{(atrasados.Count > 0 ? $", {atrasados.Count} já fora do prazo" : "")}."));
            foreach (var t in pendentes.OrderBy(t => t.Entrega ?? DateTime.MaxValue).Take(3))
            {
                var (texto, urgente) = EscolaService.Prazo(t.Entrega);
                org.Add(Ui.Linha(
                    new VerticalStackLayout { Spacing = 0, Children = { Ui.Texto(t.Titulo), Ui.Discreto(t.Disciplina) } },
                    Ui.Chip(texto, urgente ? Color.FromArgb("#F6D9D4") : null)));
            }
            org.Add(Ui.Discreto($"🔥 {ConquistasService.SequenciaAtual} dia(s) seguidos a estudar · recorde {ConquistasService.MelhorSequencia}"));
            if (pendentes.Count > 0) org.Add(Ui.Botao("Ver os meus trabalhos", () => Shell.Current.GoToAsync("Trabalhos")));
            _raiz.Add(Ui.Cartao(org));
        }
    }
}
