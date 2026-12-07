using schoolgether.Controls;
using schoolgether.Services;

namespace schoolgether.Pages
{
    /// <summary>Docente: propor um evento para o calendário. Fica pendente até a direção aprovar.</summary>
    public class ProporEventoPage : ContentPage
    {
        private readonly VerticalStackLayout _raiz = new();
        private readonly Entry _titulo = new() { Placeholder = "Ex.: Visita ao museu de ciência", MaxLength = 60 };
        private readonly Entry _local = new() { Placeholder = "Ex.: Sala 12", MaxLength = 50 };
        private readonly Editor _descricao = new() { Placeholder = "O que os alunos precisam de saber", AutoSize = EditorAutoSizeOption.TextChanges, MinimumHeightRequest = 80, MaxLength = 300 };
        private readonly DatePicker _data = new() { Date = DateTime.Today.AddDays(7), MinimumDate = DateTime.Today };
        private readonly TimePicker _inicio = new() { Time = new TimeSpan(10, 0, 0) };
        private readonly TimePicker _fim = new() { Time = new TimeSpan(11, 30, 0) };
        private readonly VerticalStackLayout _minhas = new() { Spacing = 0 };

        // a direção (conta da instituição) publica logo; o docente propõe e fica à espera
        private readonly bool _direcao = SessionService.Current?.Role == "instituicao";

        public ProporEventoPage()
        {
            Ui.Pagina(_direcao ? "Criar evento" : "Propor evento", _raiz, this);
            _raiz.Add(Ui.Titulo(_direcao ? "Criar evento" : "Propor evento"));
            _raiz.Add(Ui.Discreto(_direcao
                ? "Como direção, o evento fica logo publicado no calendário de todos."
                : "A direção da escola recebe a proposta e decide. Quando for aprovada, aparece no calendário de todos."));
            _raiz.Add(Ui.Rotulo("Título"));
            _raiz.Add(Ui.Campo(_titulo));
            _raiz.Add(Ui.Rotulo("Dia"));
            _raiz.Add(Ui.Campo(_data));
            _raiz.Add(Ui.Rotulo("Das … às …"));
            _raiz.Add(Docente.DuasColunas(Ui.Campo(_inicio), Ui.Campo(_fim)));
            _raiz.Add(Ui.Rotulo("Local"));
            _raiz.Add(Ui.Campo(_local));
            _raiz.Add(Ui.Rotulo("Descrição"));
            _raiz.Add(Ui.Campo(_descricao));
            _raiz.Add(Ui.Botao(_direcao ? "📅 Publicar no calendário" : "📨 Enviar à direção", EnviarAsync));
            _raiz.Add(Ui.Subtitulo(_direcao ? "Eventos criados pela direção" : "As minhas propostas"));
            _raiz.Add(Ui.Cartao(_minhas));
        }

        private string Autor => _direcao ? EscolaService.Instituicao : EscolaService.NomeDocenteAtual;

        protected override void OnAppearing()
        {
            base.OnAppearing();
            MostrarMinhas();
        }

        public static string Estado(PropostaEvento p) => p.Estado switch
        {
            EstadoProposta.Aprovada => "✅ Aprovado",
            EstadoProposta.Recusada => "❌ Recusado",
            _ => "⏳ À espera"
        };

        private void MostrarMinhas()
        {
            _minhas.Clear();
            var minhas = ProfessorService.Propostas.Where(p => p.Autor == Autor).OrderByDescending(p => p.Criada).ToList();
            if (minhas.Count == 0) _minhas.Add(Ui.Discreto(_direcao ? "Ainda não criaram eventos aqui." : "Ainda não propuseste eventos."));
            foreach (var p in minhas)
            {
                var texto = new VerticalStackLayout { Spacing = 0, Children = { Ui.Texto(p.Titulo), Ui.Discreto($"{p.Inicio:dd/MM} · {p.Inicio:HH:mm}–{p.Fim:HH:mm} · {p.Local}") } };
                if (p.Motivo is { } m) texto.Add(Ui.Discreto($"Direção: {m}"));
                View direita = Ui.Chip(Estado(p));
                if (p.Estado == EstadoProposta.Pendente)
                {
                    var cancelar = new Button { Text = "Cancelar", FontSize = 13, Padding = new Thickness(12, 2), MinimumHeightRequest = 34, StyleClass = new[] { "Contorno" } };
                    var id = p.Id;
                    cancelar.Clicked += async (_, _) =>
                    {
                        if (!await DisplayAlertAsync("Cancelar proposta", $"Retirar «{p.Titulo}»?", "Retirar", "Manter")) return;
                        ProfessorService.CancelarProposta(id);
                        MostrarMinhas();
                    };
                    direita = new VerticalStackLayout { Spacing = 4, Children = { Ui.Chip(Estado(p)), cancelar } };
                }
                var linha = Ui.Linha(texto, direita);
                linha.Padding = new Thickness(0, 9);
                _minhas.Add(linha);
            }
        }

        private async Task EnviarAsync()
        {
            var dia = _data.Date!.Value.Date;
            var inicio = dia + _inicio.Time!.Value;
            var fim = dia + _fim.Time!.Value;
            string? erro = string.IsNullOrWhiteSpace(_titulo.Text) ? "Escreve o título do evento."
                : string.IsNullOrWhiteSpace(_local.Text) ? "Diz onde vai ser."
                : fim <= inicio ? "A hora de fim tem de ser depois da hora de início."
                : null;
            if (erro is not null) { await DisplayAlertAsync("Falta informação", erro, "OK"); return; }
            if (!await DisplayAlertAsync(_direcao ? "Publicar evento" : "Enviar proposta",
                    $"«{_titulo.Text!.Trim()}»\n{inicio:dd/MM} · {inicio:HH:mm}–{fim:HH:mm} · {_local.Text!.Trim()}\n\n" + (_direcao ? "Fica logo visível para todos." : "A direção vai decidir."),
                    _direcao ? "Publicar" : "Enviar", "Rever"))
                return;

            ProfessorService.Propor(new PropostaEvento
            {
                Titulo = _titulo.Text.Trim(), Local = _local.Text.Trim(), Inicio = inicio, Fim = fim,
                Descricao = string.IsNullOrWhiteSpace(_descricao.Text) ? "Sem descrição." : _descricao.Text.Trim(),
                Autor = Autor
            });
            if (_direcao && ProfessorService.Propostas.LastOrDefault() is { } criado) ProfessorService.Decidir(criado.Id, true);
            _titulo.Text = _local.Text = _descricao.Text = string.Empty;
            await DisplayAlertAsync(_direcao ? "Publicado" : "Enviado", _direcao ? "O evento já está no calendário de todos." : "A proposta foi enviada à direção. Vês aqui quando for decidida.", "OK");
            MostrarMinhas();
        }
    }

    /// <summary>Instituição: aprovar ou recusar os eventos propostos pelos docentes.</summary>
    public class EventosPropostosPage : ContentPage
    {
        private readonly VerticalStackLayout _raiz = new();

        public EventosPropostosPage() => Ui.Pagina("Eventos propostos", _raiz, this);

        protected override void OnAppearing()
        {
            base.OnAppearing();
            Construir();
            _ = Animacoes.EntrarAsync(_raiz);
        }

        private void Construir()
        {
            _raiz.Clear();
            _raiz.Add(Ui.Titulo("Eventos propostos"));
            _raiz.Add(Ui.Discreto("Os docentes propõem eventos; quando os aprovas, aparecem no calendário de professores e alunos."));

            var pendentes = ProfessorService.PropostasPendentes;
            _raiz.Add(Ui.Subtitulo(pendentes.Count == 0 ? "Nada à espera ✅" : $"À espera de decisão ({pendentes.Count})"));
            foreach (var p in pendentes)
            {
                var id = p.Id;
                var conteudo = new VerticalStackLayout { Spacing = 6 };
                conteudo.Add(Ui.Discreto($"Proposto por {p.Autor} · {InstituicaoService.QuandoTexto(p.Criada)}"));
                conteudo.Add(new Label { Text = p.Titulo, Style = Ui.Estilo("CardTitle") });
                conteudo.Add(Ui.Texto($"📅 {p.Inicio.ToString("dddd, d 'de' MMMM", EscolaService.Pt)} · {p.Inicio:HH:mm}–{p.Fim:HH:mm}\n📍 {p.Local}", 14));
                conteudo.Add(Ui.Texto(p.Descricao, 14));
                var conflito = EscolaService.Eventos.FirstOrDefault(e => e.Inicio < p.Fim && p.Inicio < e.Fim);
                if (conflito is not null) conteudo.Add(Ui.Chip($"⚠️ Ao mesmo tempo que «{conflito.Titulo}»", Color.FromArgb("#FFC107").WithAlpha(0.3f)));
                conteudo.Add(Docente.DuasColunas(
                    Ui.Botao("✅ Aprovar", async () =>
                    {
                        ProfessorService.Decidir(id, true);
                        await DisplayAlertAsync("Aprovado", "O evento já está no calendário.", "OK");
                        Construir();
                    }),
                    Ui.Botao("Recusar", async () =>
                    {
                        var motivo = await DisplayPromptAsync("Recusar evento", "Explica ao docente porquê (opcional).", "Recusar", "Cancelar", maxLength: 120);
                        if (motivo is null) return;
                        ProfessorService.Decidir(id, false, motivo);
                        Construir();
                    }, contorno: true)));
                _raiz.Add(Ui.Cartao(conteudo));
            }

            var decididas = ProfessorService.Propostas.Where(p => p.Estado != EstadoProposta.Pendente).OrderByDescending(p => p.Inicio).ToList();
            if (decididas.Count > 0)
            {
                var hist = new VerticalStackLayout { Spacing = 0, Children = { Ui.Subtitulo("Já decididos") } };
                foreach (var p in decididas)
                {
                    var linha = Ui.Linha(new VerticalStackLayout { Spacing = 0, Children = { Ui.Texto(p.Titulo), Ui.Discreto($"{p.Inicio:dd/MM} · {p.Autor}") } }, Ui.Chip(ProporEventoPage.Estado(p)));
                    linha.Padding = new Thickness(0, 8);
                    hist.Add(linha);
                }
                _raiz.Add(Ui.Cartao(hist));
            }
        }
    }

    /// <summary>Docente: os manuais que escreveu, para abrir, editar ou apagar.</summary>
    public class MeusManuaisPage : ContentPage
    {
        private readonly VerticalStackLayout _raiz = new();

        public MeusManuaisPage() => Ui.Pagina("Os meus manuais", _raiz, this);

        protected override void OnAppearing()
        {
            base.OnAppearing();
            Construir();
            _ = Animacoes.EntrarAsync(_raiz);
        }

        private void Construir()
        {
            _raiz.Clear();
            _raiz.Add(Ui.Titulo("Os meus manuais 📖"));
            _raiz.Add(Ui.Discreto("Escreve a matéria com capítulos, páginas e um desafio no fim de cada capítulo. Os alunos encontram-no no catálogo da Biblioteca."));
            _raiz.Add(Ui.Botao("+ Novo manual", () => Shell.Current.GoToAsync("EditarManual")));

            var criados = ManuaisService.Criados.OrderByDescending(c => c.Atualizado).ToList();
            if (criados.Count == 0)
                _raiz.Add(Ui.Cartao(Ui.Discreto("Ainda não escreveste nenhum manual.")));
            foreach (var c in criados)
            {
                var m = c.Manual;
                var titulo = Uri.EscapeDataString(m.Titulo);
                var conteudo = new VerticalStackLayout { Spacing = 6 };
                conteudo.Add(Ui.Discreto($"{m.Disciplina} · {m.Capitulos.Length} {(m.Capitulos.Length == 1 ? "capítulo" : "capítulos")} · {m.TotalPaginas} {(m.TotalPaginas == 1 ? "página" : "páginas")}"));
                conteudo.Add(new Label { Text = m.Titulo, Style = Ui.Estilo("CardTitle") });
                conteudo.Add(Ui.Discreto($"Atualizado {InstituicaoService.QuandoTexto(c.Atualizado)}"));
                var botoes = new Grid { ColumnDefinitions = { new(GridLength.Star), new(GridLength.Star), new(GridLength.Star) }, ColumnSpacing = 6 };
                botoes.Add(Ui.Botao("Abrir", () => Shell.Current.GoToAsync($"Manual?titulo={titulo}")), 0);
                botoes.Add(Ui.Botao("Editar", () => Shell.Current.GoToAsync($"EditarManual?titulo={titulo}"), contorno: true), 1);
                botoes.Add(Ui.Botao("Apagar", async () =>
                {
                    if (!await DisplayAlertAsync("Apagar manual", $"Apagar «{m.Titulo}»? Sai do catálogo e os alunos deixam de o ver.", "Apagar", "Cancelar")) return;
                    ManuaisService.ApagarCriado(m.Titulo);
                    Construir();
                }, contorno: true), 2);
                conteudo.Add(botoes);
                _raiz.Add(Ui.Cartao(conteudo));
            }
        }
    }

    /// <summary>Docente: escrever ou editar um manual (capítulos → páginas, com «a reter», exemplo e desafio).</summary>
    [QueryProperty(nameof(TituloOriginal), "titulo")]
    public class EditarManualPage : ContentPage
    {
        private class PaginaEd { public string Titulo = "", Texto = "", Pontos = "", Exemplo = ""; public bool Codigo; }
        private class CapituloEd
        {
            public string Emoji = "📘", Titulo = "";
            public List<PaginaEd> Paginas = new() { new() };
            public string Pergunta = "", Certa = "", Errada1 = "", Errada2 = "", Explicacao = "";
        }

        private readonly VerticalStackLayout _raiz = new();
        private readonly VerticalStackLayout _capitulosArea = new() { Spacing = 14 };
        private readonly Entry _titulo = new() { Placeholder = "Ex.: Vetores sem medo", MaxLength = 60 };
        private readonly Picker _disciplina = new() { Title = "Disciplina" };
        private readonly Editor _descricao = new() { Placeholder = "Uma frase sobre o que o aluno vai aprender", AutoSize = EditorAutoSizeOption.TextChanges, MaxLength = 200 };
        private readonly List<CapituloEd> _capitulos = new() { new() };
        private readonly List<string> _disciplinas;
        private bool _preenchido;

        public string TituloOriginal { get; set; } = string.Empty;

        public EditarManualPage()
        {
            Ui.Pagina("Escrever manual", _raiz, this);
            _disciplinas = EscolaService.Turmas.SelectMany(t => t.Disciplinas).Select(d => d.Nome)
                .Concat(ManuaisService.Todos.Select(m => m.Disciplina)).Distinct().OrderBy(d => d).ToList();
            _disciplinas.Insert(0, EscolaService.Turmas.SelectMany(t => t.Disciplinas).FirstOrDefault(d => d.Professor == EscolaService.NomeDocente)?.Nome ?? "Programação");
            _disciplinas = _disciplinas.Distinct().ToList();
            _disciplina.ItemsSource = _disciplinas;
            _disciplina.SelectedIndex = 0;

            _raiz.Add(Ui.Titulo("Escrever manual"));
            _raiz.Add(Ui.Discreto("Divide a matéria em capítulos curtos. Cada página tem uma explicação, os pontos a reter e, se quiseres, um exemplo."));
            _raiz.Add(Ui.Rotulo("Título"));
            _raiz.Add(Ui.Campo(_titulo));
            _raiz.Add(Ui.Rotulo("Disciplina"));
            _raiz.Add(Ui.Campo(_disciplina));
            _raiz.Add(Ui.Rotulo("Descrição"));
            _raiz.Add(Ui.Campo(_descricao));
            _raiz.Add(_capitulosArea);
            _raiz.Add(Ui.Botao("+ Capítulo", () => { _capitulos.Add(new()); Desenhar(); return Task.CompletedTask; }, contorno: true));
            _raiz.Add(Ui.Botao("💾 Guardar e publicar", GuardarAsync));
        }

        protected override void OnAppearing()
        {
            base.OnAppearing();
            if (_preenchido) return;
            _preenchido = true;

            var original = Uri.UnescapeDataString(TituloOriginal ?? "");
            if (original.Length > 0 && ManuaisService.Criados.FirstOrDefault(c => c.Manual.Titulo == original)?.Manual is { } m)
            {
                Title = "Editar manual";
                _titulo.Text = m.Titulo;
                _descricao.Text = m.Descricao;
                var i = _disciplinas.IndexOf(m.Disciplina);
                if (i < 0) { _disciplinas.Add(m.Disciplina); _disciplina.ItemsSource = _disciplinas.ToList(); i = _disciplinas.Count - 1; }
                _disciplina.SelectedIndex = i;
                _capitulos.Clear();
                foreach (var c in m.Capitulos)
                {
                    var ed = new CapituloEd
                    {
                        Emoji = c.Emoji, Titulo = c.Titulo,
                        Paginas = c.Paginas.Select(p => new PaginaEd { Titulo = p.Titulo, Texto = p.Texto, Pontos = string.Join("\n", p.Pontos ?? Array.Empty<string>()), Exemplo = p.Exemplo ?? "", Codigo = p.Codigo }).ToList()
                    };
                    if (c.Teste is { } d)
                    {
                        ed.Pergunta = d.Texto; ed.Explicacao = d.Explicacao; ed.Certa = d.Opcoes[d.Certa];
                        var erradas = d.Opcoes.Where((_, k) => k != d.Certa).ToList();
                        ed.Errada1 = erradas.ElementAtOrDefault(0) ?? ""; ed.Errada2 = erradas.ElementAtOrDefault(1) ?? "";
                    }
                    _capitulos.Add(ed);
                }
            }
            Desenhar();
        }

        private static Entry Linha(string placeholder, string valor, Action<string> mudar, int max = 80)
        {
            var e = new Entry { Placeholder = placeholder, Text = valor, MaxLength = max };
            e.TextChanged += (_, a) => mudar(a.NewTextValue ?? "");
            return e;
        }

        private static Editor Texto(string placeholder, string valor, Action<string> mudar, double altura = 90, bool codigo = false)
        {
            var e = new Editor { Placeholder = placeholder, Text = valor, AutoSize = EditorAutoSizeOption.TextChanges, MinimumHeightRequest = altura };
            if (codigo) e.FontFamily = "monospace";
            e.TextChanged += (_, a) => mudar(a.NewTextValue ?? "");
            return e;
        }

        private static Button Pequeno(string texto, Action acao)
        {
            var b = new Button { Text = texto, FontSize = 13, Padding = new Thickness(12, 2), MinimumHeightRequest = 34, StyleClass = new[] { "Contorno" } };
            b.Clicked += (_, _) => acao();
            return b;
        }

        private void Desenhar()
        {
            _capitulosArea.Clear();
            for (var ci = 0; ci < _capitulos.Count; ci++)
            {
                var cap = _capitulos[ci];
                var indiceCap = ci;
                var caixa = new VerticalStackLayout { Spacing = 8 };
                caixa.Add(Ui.Linha(Ui.Subtitulo($"Capítulo {ci + 1}"),
                    _capitulos.Count > 1 ? Pequeno("Remover", () => { _capitulos.RemoveAt(indiceCap); Desenhar(); }) : new Label()));
                var cabecalho = new Grid { ColumnDefinitions = { new(new GridLength(64)), new(GridLength.Star) }, ColumnSpacing = 8 };
                cabecalho.Add(Ui.Campo(Linha("📘", cap.Emoji, v => cap.Emoji = v, 4)), 0);
                cabecalho.Add(Ui.Campo(Linha("Título do capítulo", cap.Titulo, v => cap.Titulo = v)), 1);
                caixa.Add(cabecalho);

                for (var pi = 0; pi < cap.Paginas.Count; pi++)
                {
                    var pag = cap.Paginas[pi];
                    var indicePag = pi;
                    var p = new VerticalStackLayout { Spacing = 6, Margin = new Thickness(0, 6, 0, 0) };
                    p.Add(Ui.Linha(Ui.Rotulo($"Página {pi + 1}"),
                        cap.Paginas.Count > 1 ? Pequeno("✕", () => { cap.Paginas.RemoveAt(indicePag); Desenhar(); }) : new Label()));
                    p.Add(Ui.Campo(Linha("Título da página", pag.Titulo, v => pag.Titulo = v)));
                    p.Add(Ui.Campo(Texto("Explicação da matéria", pag.Texto, v => pag.Texto = v, 110)));
                    p.Add(Ui.Campo(Texto("💡 A reter — um ponto por linha (opcional)", pag.Pontos, v => pag.Pontos = v, 60)));
                    p.Add(Ui.Campo(Texto("Exemplo (opcional)", pag.Exemplo, v => pag.Exemplo = v, 50, pag.Codigo)));
                    var codigo = new Switch { IsToggled = pag.Codigo };
                    codigo.Toggled += (_, e) => { pag.Codigo = e.Value; Desenhar(); };
                    p.Add(Ui.Linha(Ui.Discreto("O exemplo é código (letra de largura fixa)"), codigo));
                    caixa.Add(p);
                }
                caixa.Add(Ui.Botao("+ Página", () => { cap.Paginas.Add(new()); Desenhar(); return Task.CompletedTask; }, contorno: true));

                var desafio = new VerticalStackLayout { Spacing = 6, Margin = new Thickness(0, 8, 0, 0) };
                desafio.Add(Ui.Rotulo("🏁 Desafio do capítulo (opcional)"));
                desafio.Add(Ui.Campo(Linha("Pergunta", cap.Pergunta, v => cap.Pergunta = v, 150)));
                desafio.Add(Ui.Campo(Linha("Resposta certa", cap.Certa, v => cap.Certa = v)));
                desafio.Add(Ui.Campo(Linha("Resposta errada", cap.Errada1, v => cap.Errada1 = v)));
                desafio.Add(Ui.Campo(Linha("Outra resposta errada", cap.Errada2, v => cap.Errada2 = v)));
                desafio.Add(Ui.Campo(Linha("Explicação (aparece depois de responder)", cap.Explicacao, v => cap.Explicacao = v, 200)));
                caixa.Add(desafio);

                _capitulosArea.Add(Ui.Cartao(caixa));
            }
        }

        private async Task GuardarAsync()
        {
            var titulo = _titulo.Text?.Trim() ?? "";
            var original = Uri.UnescapeDataString(TituloOriginal ?? "");
            var editar = original.Length > 0 && ManuaisService.Criados.Any(c => c.Manual.Titulo == original);
            string? erro = titulo.Length < 3 ? "Escreve um título com pelo menos 3 letras."
                : !ManuaisService.TituloLivre(titulo, editar ? original : null) ? "Já existe um manual com esse título."
                : _capitulos.Any(c => string.IsNullOrWhiteSpace(c.Titulo)) ? "Dá um título a todos os capítulos."
                : _capitulos.Any(c => c.Paginas.Any(p => string.IsNullOrWhiteSpace(p.Titulo) || string.IsNullOrWhiteSpace(p.Texto))) ? "Cada página precisa de título e de explicação."
                : _capitulos.Any(c => c.Pergunta.Trim().Length > 0 && (c.Certa.Trim().Length == 0 || c.Errada1.Trim().Length == 0)) ? "Num desafio, escreve a resposta certa e pelo menos uma errada (ou apaga a pergunta)."
                : null;
            if (erro is not null) { await DisplayAlertAsync("Falta informação", erro, "OK"); return; }

            var capitulos = _capitulos.Select((c, ci) =>
            {
                var paginas = c.Paginas.Select(p =>
                {
                    var pontos = p.Pontos.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
                    return new Pagina(p.Titulo.Trim(), p.Texto.Trim(), pontos.Length > 0 ? pontos : null,
                        string.IsNullOrWhiteSpace(p.Exemplo) ? null : p.Exemplo.TrimEnd(), p.Codigo && !string.IsNullOrWhiteSpace(p.Exemplo));
                }).ToArray();

                Desafio? teste = null;
                if (c.Pergunta.Trim().Length > 0)
                {
                    var opcoes = new[] { c.Certa, c.Errada1, c.Errada2 }.Select(o => o.Trim()).Where(o => o.Length > 0).ToList();
                    // a resposta certa não fica sempre em primeiro: roda conforme o capítulo
                    var desvio = ci % opcoes.Count;
                    var rodadas = opcoes.Skip(opcoes.Count - desvio).Concat(opcoes.Take(opcoes.Count - desvio)).ToArray();
                    teste = new Desafio(c.Pergunta.Trim(), rodadas, desvio,
                        string.IsNullOrWhiteSpace(c.Explicacao) ? $"A resposta certa é «{c.Certa.Trim()}»." : c.Explicacao.Trim());
                }
                return new Capitulo(string.IsNullOrWhiteSpace(c.Emoji) ? "📘" : c.Emoji.Trim(), c.Titulo.Trim(), paginas, teste);
            }).ToArray();

            var disciplina = _disciplina.SelectedIndex >= 0 ? _disciplinas[_disciplina.SelectedIndex] : "Geral";
            var descricao = string.IsNullOrWhiteSpace(_descricao.Text) ? $"Manual de {disciplina} escrito por {EscolaService.NomeDocenteAtual}." : _descricao.Text.Trim();
            var manual = new Manual(titulo, disciplina, descricao, capitulos);

            ManuaisService.GuardarCriado(manual, EscolaService.NomeDocenteAtual, editar ? original : null);
            await DisplayAlertAsync(editar ? "Guardado" : "Publicado", $"«{titulo}» já está no catálogo da Biblioteca, com {manual.TotalPaginas} {(manual.TotalPaginas == 1 ? "página" : "páginas")}.", "OK");
            await Shell.Current.GoToAsync("..");
        }
    }
}
