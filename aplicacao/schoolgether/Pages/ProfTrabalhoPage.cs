using schoolgether.Controls;
using schoolgether.Services;

namespace schoolgether.Pages
{
    /// <summary>Professor: um trabalho com estatísticas da turma, temas difíceis e a lista de alunos para dar nota.</summary>
    [QueryProperty(nameof(TrabalhoId), "id")]
    public class ProfTrabalhoPage : ContentPage
    {
        private readonly VerticalStackLayout _raiz = new();
        private string _filtro = "Todos";

        public string TrabalhoId { get; set; } = string.Empty;

        private int Numero => int.TryParse(TrabalhoId, out var id) ? id : 0;

        public ProfTrabalhoPage() => Ui.Pagina("Trabalho", _raiz, this);

        protected override void OnAppearing()
        {
            base.OnAppearing();
            Construir();
            _ = Animacoes.EntrarAsync(_raiz);
        }

        private void Construir()
        {
            _raiz.Clear();
            var t = EscolaService.Trabalhos.FirstOrDefault(x => x.Id == Numero);
            if (t is null) return;

            var entregas = ProfessorService.Entregas(t);
            var naApp = TarefasService.TemPerguntas(t.Id);
            var comNota = entregas.Where(e => e.Nota is not null).Select(e => e.Nota!.Value).ToList();
            var media = EscolaService.Media(comNota);

            _raiz.Add(Ui.Discreto($"{t.Disciplina} · turma {t.TurmaId} · {EscolaService.Prazo(t.Entrega).Texto}"));
            _raiz.Add(Ui.Titulo(t.Titulo));
            _raiz.Add(Ui.Texto(t.Descricao));

            // números principais
            var numeros = new Grid { ColumnDefinitions = { new(GridLength.Star), new(GridLength.Star), new(GridLength.Star) }, ColumnSpacing = 8 };
            numeros.Add(Ui.Numero($"{entregas.Count(e => e.Entregou)}/{entregas.Count}", "entregaram"), 0);
            numeros.Add(Ui.Numero(media is null ? "–" : EscolaService.Formatar(media.Value), "média"), 1);
            numeros.Add(Ui.Numero(comNota.Count == 0 ? "–" : $"{100 * comNota.Count(n => n >= 9.5) / comNota.Count}%", "positivas"), 2);
            _raiz.Add(numeros);

            // distribuição das notas
            if (comNota.Count > 0)
            {
                var faixas = new (string Nome, Func<double, bool> Teste, Color Cor)[]
                {
                    ("0–9", n => n < 9.5, Ui.Vermelho),
                    ("10–13", n => n >= 9.5 && n < 13.5, Color.FromArgb("#FFC107")),
                    ("14–16", n => n >= 13.5 && n < 16.5, Color.FromArgb("#8BC34A")),
                    ("17–20", n => n >= 16.5, Ui.Verde)
                };
                var dist = new VerticalStackLayout { Spacing = 10, Children = { Ui.Subtitulo("Distribuição das notas") } };
                foreach (var f in faixas)
                {
                    var qtd = comNota.Count(f.Teste);
                    var barra = new ProgressBar { Progress = 0, ProgressColor = f.Cor, VerticalOptions = LayoutOptions.Center };
                    var linha = new Grid { ColumnDefinitions = { new(new GridLength(56)), new(GridLength.Star), new(new GridLength(30)) }, ColumnSpacing = 10 };
                    linha.Add(Ui.Texto(f.Nome, 14), 0);
                    linha.Add(barra, 1);
                    linha.Add(new Label { Text = qtd.ToString(), FontFamily = "OpenSansSemibold", HorizontalTextAlignment = TextAlignment.End }, 2);
                    dist.Add(linha);
                    _ = barra.ProgressTo((double)qtd / comNota.Count, 700, Easing.CubicOut);
                }
                _raiz.Add(Ui.Cartao(dist));
            }

            // temas onde a turma tem mais dificuldade
            if (naApp)
            {
                var temas = ProfessorService.TemasDaTurma(entregas);
                var cartao = new VerticalStackLayout { Spacing = 10, Children = { Ui.Subtitulo("Temas por dominar na turma") } };
                if (temas.Count == 0) cartao.Add(Ui.Discreto("Ainda ninguém enviou."));
                foreach (var r in temas)
                {
                    var barra = new ProgressBar { Progress = 0, ProgressColor = r.Percentagem >= 0.75 ? Ui.Verde : r.Percentagem >= 0.5 ? Color.FromArgb("#FFC107") : Ui.Vermelho };
                    cartao.Add(new VerticalStackLayout
                    {
                        Spacing = 4,
                        Children = { Ui.Linha(Ui.Texto(r.Tema), new Label { Text = $"{r.Percentagem:P0} certas", FontFamily = "OpenSansSemibold" }), barra }
                    });
                    _ = barra.ProgressTo(r.Percentagem, 700, Easing.CubicOut);
                }
                if (temas.FirstOrDefault() is { Percentagem: < 0.75 } pior)
                    cartao.Add(new Label { Text = $"💡 Sugestão: revê \"{pior.Tema}\" na próxima aula, é onde a turma erra mais.", FontSize = 14, Margin = new Thickness(0, 4, 0, 0) });
                _raiz.Add(Ui.Cartao(cartao));
            }

            // filtros e lista de alunos
            _raiz.Add(Ui.Subtitulo("Alunos"));
            var filtros = new HorizontalStackLayout { Spacing = 8 };
            foreach (var f in new[] { "Todos", "Por corrigir", "Não entregaram" })
            {
                var b = new Button { Text = f, FontSize = 13, Padding = new Thickness(14, 6), StyleClass = new[] { f == _filtro ? "SegmentoAtivo" : "SegmentoInativo" } };
                b.Clicked += (_, _) => { _filtro = f; Construir(); };
                filtros.Add(b);
            }
            _raiz.Add(new ScrollView { Orientation = ScrollOrientation.Horizontal, Content = filtros });

            var mostrados = _filtro switch
            {
                "Por corrigir" => entregas.Where(e => e.Entregou && e.Nota is null),
                "Não entregaram" => entregas.Where(e => !e.Entregou),
                _ => entregas
            };
            var lista = new VerticalStackLayout { Spacing = 0 };
            foreach (var e in mostrados)
                lista.Add(LinhaAluno(t, e, naApp));
            if (lista.Children.Count == 0)
                lista.Add(Ui.Discreto("Nenhum aluno neste filtro. 🎉"));
            _raiz.Add(Ui.Cartao(lista));

            if (t.Id >= 100)
            {
                var gestao = new Grid { ColumnDefinitions = { new(GridLength.Star), new(GridLength.Star) }, ColumnSpacing = 8 };
                gestao.Add(Ui.Botao("✏️ Editar", () => Shell.Current.GoToAsync($"CriarTrabalho?id={t.Id}"), contorno: true), 0);
                gestao.Add(Ui.Botao("🗑️ Apagar", async () =>
                {
                    if (!await DisplayAlertAsync("Apagar trabalho", $"Apagar \"{t.Titulo}\"? Os alunos deixam de o ver.", "Apagar", "Cancelar")) return;
                    ProfessorService.ApagarCriado(t.Id);
                    await Shell.Current.GoToAsync("..");
                }, contorno: true), 1);
                _raiz.Add(gestao);
            }
        }

        private View LinhaAluno(EscolaService.Trabalho t, EntregaAluno e, bool naApp)
        {
            var (estado, cor) = !e.Entregou ? ("Não entregou", Ui.Cor("Gray300", "Gray500"))
                : e.Nota is { } n ? (EscolaService.Formatar(n), n >= 9.5 ? Ui.Verde : Ui.Vermelho)
                : ("Por corrigir", Color.FromArgb("#FFC107"));

            var nome = new VerticalStackLayout
            {
                Spacing = 0,
                VerticalOptions = LayoutOptions.Center,
                Children = { Ui.Texto(e.Nome) }
            };
            if (e.EstaConta) nome.Add(Ui.Discreto("conta de demonstração deste telemóvel"));
            else if (e.Submissao is not null) nome.Add(Ui.Discreto($"enviado {e.Submissao.Enviado:dd/MM HH:mm}"));

            var linha = Ui.Linha(nome, Ui.Chip(estado, cor.WithAlpha(0.3f)));
            linha.Padding = new Thickness(0, 10);
            var caixa = new ContentView { Content = linha };
            caixa.GestureRecognizers.Add(new TapGestureRecognizer { Command = new Command(async () => await AbrirAluno(t, e, naApp)) });
            return caixa;
        }

        private async Task AbrirAluno(EscolaService.Trabalho t, EntregaAluno e, bool naApp)
        {
            if (!e.Entregou)
            {
                if (await DisplayAlertAsync(e.Nome, "Ainda não entregou este trabalho.", "Ver ficha do aluno", "OK"))
                    await AbrirFicha(t, e);
                return;
            }

            if (naApp && e.Submissao is { } s)
            {
                var temas = string.Join("\n", TarefasService.PorTema(s).Select(r => $"• {r.Tema}: {r.Certas}/{r.Total}"));
                const string ficha = "👤 Ver ficha do aluno", comentar = "💬 Escrever comentário";
                var escolha = await DisplayActionSheetAsync($"{e.Nome} · nota {EscolaService.Formatar(e.Nota ?? 0)} · {TarefasService.Certas(s)}/{TarefasService.Perguntas[t.Id].Length} certas\n{temas}", "Fechar", null, comentar, ficha);
                if (escolha == ficha) await AbrirFicha(t, e);
                else if (escolha == comentar && await PedirComentarioAsync(this, t, e.Nome)) Construir();
                return;
            }

            if (await AcoesEntregaAsync(this, t, e)) Construir();
        }

        /// <summary>Trabalho entregue fora da app: ver o que o aluno enviou, dar nota e comentar. Devolve true se algo mudou.</summary>
        public static async Task<bool> AcoesEntregaAsync(Page pagina, EscolaService.Trabalho t, EntregaAluno e)
        {
            const string ver = "📎 Ver a entrega", nota = "📊 Dar nota", comentar = "💬 Escrever comentário";
            var entrega = e.EstaConta ? AlunoService.EntregaDe(t.Id) : null;
            var opcoes = new List<string>();
            if (entrega is not null) opcoes.Add(ver);
            opcoes.Add(nota);
            opcoes.Add(comentar);
            var mudou = false;
            while (true)
            {
                var titulo = $"{e.Nome} · {(ProfessorService.NotaManual(t.Id, e.Nome) is { } n ? $"nota {EscolaService.Formatar(n)}" : "sem nota")}";
                var escolha = await pagina.DisplayActionSheetAsync(titulo, "Fechar", null, opcoes.ToArray());
                if (escolha == ver && entrega is not null)
                {
                    var texto = entrega.Texto.Length > 0 ? entrega.Texto : "(sem texto)";
                    var temFicheiro = entrega.Ficheiro is { } f && File.Exists(f);
                    var abrir = await pagina.DisplayAlertAsync($"Entrega de {e.Nome}", $"{entrega.Quando:dd/MM HH:mm}{(t.Entrega is { } p && entrega.Quando > p ? " · fora do prazo" : "")}\n\n{texto}{(temFicheiro ? $"\n\n📎 {entrega.NomeFicheiro}" : "")}", temFicheiro ? "Abrir ficheiro" : "OK", "Voltar");
                    if (abrir && temFicheiro)
                        await Launcher.Default.OpenAsync(new OpenFileRequest(entrega.NomeFicheiro ?? "Entrega", new ReadOnlyFile(entrega.Ficheiro!)));
                }
                else if (escolha == nota) mudou |= await PedirNotaAsync(pagina, t, e with { Nota = ProfessorService.NotaManual(t.Id, e.Nome) });
                else if (escolha == comentar) mudou |= await PedirComentarioAsync(pagina, t, e.Nome);
                else return mudou;
            }
        }

        public static async Task<bool> PedirComentarioAsync(Page pagina, EscolaService.Trabalho t, string aluno)
        {
            var texto = await pagina.DisplayPromptAsync($"Comentário para {aluno}", $"«{t.Titulo}» — o aluno vê-o junto da nota. Deixa vazio para apagar.", "Guardar", "Cancelar",
                "Ex.: Muito bem! Revê só os nomes das variáveis.", maxLength: 300, initialValue: ProfessorService.Comentario(t.Id, aluno) ?? string.Empty);
            if (texto is null) return false;
            ProfessorService.Comentar(t.Id, aluno, texto);
            return true;
        }

        private static Task AbrirFicha(EscolaService.Trabalho t, EntregaAluno e) =>
            Shell.Current.GoToAsync($"AlunoDocente?turma={t.TurmaId}&nome={Uri.EscapeDataString(e.Nome)}");

        /// <summary>Pede ao professor a nota (0–20, arredondada a 0,5) de um trabalho entregue fora da app. Devolve true se guardou.</summary>
        public static async Task<bool> PedirNotaAsync(Page pagina, EscolaService.Trabalho t, EntregaAluno e)
        {
            var texto = await pagina.DisplayPromptAsync($"Nota de {e.Nome}", $"\"{t.Titulo}\"\nEscreve a nota de 0 a 20.", "Guardar", "Cancelar",
                "Ex.: 15,5", maxLength: 4, keyboard: Keyboard.Numeric, initialValue: e.Nota is { } n ? EscolaService.Formatar(n) : string.Empty);
            if (texto is null) return false;
            if (!double.TryParse(texto.Replace('.', ','), System.Globalization.NumberStyles.Number, EscolaService.Pt, out var nota) || nota < 0 || nota > 20)
            {
                await pagina.DisplayAlertAsync("Nota inválida", "A nota tem de ser um número de 0 a 20.", "OK");
                return false;
            }
            ProfessorService.DarNota(t.Id, e.Nome, Math.Round(nota * 2, MidpointRounding.AwayFromZero) / 2);
            return true;
        }
    }
}
