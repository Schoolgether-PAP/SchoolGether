using schoolgether.Controls;
using schoolgether.Services;

namespace schoolgether.Pages
{
    /// <summary>Professor: lista dos trabalhos das suas turmas com entregas, média e por corrigir.</summary>
    public class ProfTrabalhosPage : ContentPage
    {
        private readonly VerticalStackLayout _raiz = new();
        private readonly VerticalStackLayout _lista = new() { Spacing = 14 };
        private readonly Label _resumo = Ui.Discreto(string.Empty);

        public ProfTrabalhosPage()
        {
            Ui.Pagina("Trabalhos e notas", _raiz, this);
            _raiz.Add(Ui.Titulo("Trabalhos e notas"));
            _raiz.Add(_resumo);

            var acoes = new Grid { ColumnDefinitions = { new(GridLength.Star), new(GridLength.Star) }, ColumnSpacing = 8 };
            acoes.Add(Ui.Botao("+ Criar trabalho", () => Shell.Current.GoToAsync("CriarTrabalho")), 0);
            acoes.Add(Ui.Botao("📢 Avisos", () => Shell.Current.GoToAsync("Avisos"), contorno: true), 1);
            _raiz.Add(acoes);
            _raiz.Add(Ui.Botao("🔑 Disciplinas opcionais e códigos", () => Shell.Current.GoToAsync("ProfOpcionais"), contorno: true));
            _raiz.Add(_lista);
        }

        protected override void OnAppearing()
        {
            base.OnAppearing();
            Carregar();
            _ = Animacoes.EntrarAsync(_lista);
        }

        private void Carregar()
        {
            _lista.Clear();
            var trabalhos = ProfessorService.TrabalhosDoDocente();
            var porCorrigirTotal = 0;

            foreach (var t in trabalhos)
            {
                var entregas = ProfessorService.Entregas(t);
                var entregues = entregas.Count(e => e.Entregou);
                var porCorrigir = entregas.Count(e => e.Entregou && e.Nota is null);
                porCorrigirTotal += porCorrigir;
                var media = EscolaService.Media(entregas.Where(e => e.Nota is not null).Select(e => e.Nota!.Value));
                var naApp = TarefasService.TemPerguntas(t.Id);
                var (prazo, urgente) = EscolaService.Prazo(t.Entrega);

                var barra = new ProgressBar { Progress = 0, ProgressColor = Ui.Verde };
                var conteudo = new VerticalStackLayout
                {
                    Spacing = 8,
                    Children =
                    {
                        Ui.Linha(Ui.Discreto($"{t.Disciplina} · turma {t.TurmaId}"), Ui.Chip(prazo, urgente ? Ui.Cor("ErrorLight", "ErrorDark").WithAlpha(0.25f) : null)),
                        new Label { Text = t.Titulo, Style = Ui.Estilo("CardTitle") },
                        Ui.Texto(naApp ? $"📝 Feito na app · {TarefasService.Perguntas[t.Id].Length} perguntas · correção automática" : "📄 Entregue fora da app · nota dada por ti", 14),
                        barra,
                        Ui.Linha(Ui.Discreto($"{entregues} de {entregas.Count} entregaram"),
                                 new Label { Text = media is null ? "sem notas" : $"média {EscolaService.Formatar(media.Value)}", FontFamily = "OpenSansSemibold", VerticalOptions = LayoutOptions.Center })
                    }
                };
                if (porCorrigir > 0)
                    conteudo.Add(Ui.Chip($"✏️ {porCorrigir} por corrigir", Color.FromArgb("#FFC107").WithAlpha(0.3f)).Also(c => c.HorizontalOptions = LayoutOptions.Start));

                var cartao = Ui.Cartao(conteudo);
                var id = t.Id;
                cartao.GestureRecognizers.Add(new TapGestureRecognizer
                {
                    Command = new Command(async () =>
                    {
                        await Animacoes.ToqueAsync(cartao);
                        await Shell.Current.GoToAsync($"ProfTrabalho?id={id}");
                    })
                });
                _lista.Add(cartao);
                _ = barra.ProgressTo(entregas.Count == 0 ? 0 : (double)entregues / entregas.Count, 600, Easing.CubicOut);
            }

            _resumo.Text = trabalhos.Count == 0
                ? "Ainda não há trabalhos. Cria o primeiro!"
                : $"{trabalhos.Count} trabalhos · {porCorrigirTotal} entregas por corrigir. Toca num trabalho para ver os alunos.";
        }
    }
}
