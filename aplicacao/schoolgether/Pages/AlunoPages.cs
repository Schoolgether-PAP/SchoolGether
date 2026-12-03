using schoolgether.Controls;
using schoolgether.Services;

namespace schoolgether.Pages
{
    /// <summary>Aluno: entregar um trabalho feito fora da app, com texto e/ou ficheiro (foto, PDF…), ou ver a entrega já feita.</summary>
    [QueryProperty(nameof(TrabalhoId), "id")]
    public class EntregarTrabalhoPage : ContentPage
    {
        private readonly VerticalStackLayout _raiz = new();
        private readonly Editor _texto = new() { Placeholder = "Escreve aqui a resposta, um resumo do que fizeste ou uma nota para o professor", AutoSize = EditorAutoSizeOption.TextChanges, MinimumHeightRequest = 120, MaxLength = 2000 };
        private readonly Label _ficheiroLabel = Ui.Discreto("Nenhum ficheiro escolhido.");
        private FileResult? _ficheiro;
        private bool _editar;

        public string TrabalhoId { get; set; } = string.Empty;
        private int Numero => int.TryParse(TrabalhoId, out var id) ? id : 0;

        public EntregarTrabalhoPage() => Ui.Pagina("Entregar trabalho", _raiz, this);

        protected override void OnAppearing()
        {
            base.OnAppearing();
            Construir();
        }

        private void Construir()
        {
            _raiz.Clear();
            if (EscolaService.Trabalhos.FirstOrDefault(t => t.Id == Numero) is not { } t) return;
            var entrega = AlunoService.EntregaDe(t.Id);
            var (prazo, urgente) = EscolaService.Prazo(t.Entrega);

            _raiz.Add(Ui.Discreto($"{t.Disciplina} · {(t.Entrega is { } d ? $"entrega {d:dd/MM HH:mm} ({prazo})" : "sem data")}"));
            _raiz.Add(Ui.Titulo(t.Titulo));
            _raiz.Add(Ui.Texto(t.Descricao));

            if (entrega is not null && !_editar)
            {
                var feita = new VerticalStackLayout { Spacing = 8 };
                feita.Add(Ui.Subtitulo("✅ Entregue"));
                feita.Add(Ui.Discreto($"A {entrega.Quando.ToString("d 'de' MMMM 'às' HH:mm", EscolaService.Pt)}" + (t.Entrega is { } p && entrega.Quando > p ? " · fora do prazo" : "")));
                if (entrega.Texto.Length > 0) feita.Add(Ui.Texto(entrega.Texto));
                if (entrega.Ficheiro is { } f && File.Exists(f))
                    feita.Add(Ui.Botao($"📎 Abrir {entrega.NomeFicheiro}", () => Launcher.Default.OpenAsync(new OpenFileRequest(entrega.NomeFicheiro ?? "Entrega", new ReadOnlyFile(f))), contorno: true));
                _raiz.Add(Ui.Cartao(feita));

                var nota = ProfessorService.NotaManual(t.Id, AlunoService.Nome);
                var comentario = ProfessorService.Comentario(t.Id, AlunoService.Nome);
                if (nota is not null || comentario is not null)
                {
                    var avaliacao = new VerticalStackLayout { Spacing = 6, Children = { Ui.Subtitulo(nota is { } n ? $"📊 Nota: {EscolaService.Formatar(n)}" : "📊 Ainda sem nota") } };
                    if (comentario is not null) avaliacao.Add(Ui.Texto($"💬 «{comentario}»"));
                    _raiz.Add(Ui.Cartao(avaliacao));
                }
                else _raiz.Add(Ui.Discreto("O professor ainda não deu nota."));

                if (nota is null)
                    _raiz.Add(Docente.DuasColunas(
                        Ui.Botao("✏️ Alterar", () => { _editar = true; _texto.Text = entrega.Texto; Construir(); return Task.CompletedTask; }, contorno: true),
                        Ui.Botao("Anular entrega", async () =>
                        {
                            if (!await DisplayAlertAsync("Anular entrega", "O trabalho volta a ficar por entregar e o ficheiro é apagado.", "Anular", "Cancelar")) return;
                            AlunoService.AnularEntrega(t.Id);
                            LembretesService.Agendar();
                            Construir();
                        }, contorno: true)));
                _raiz.Add(Ui.Botao("❓ Perguntar ao professor", () => Shell.Current.GoToAsync($"Duvidas?trabalho={t.Id}"), contorno: true));
                return;
            }

            if (urgente && t.Entrega is { } limite && limite < DateTime.Now)
                _raiz.Add(Ui.Chip("⚠️ O prazo já passou: a entrega fica marcada como fora do prazo", Ui.Vermelho.WithAlpha(0.25f)));

            _raiz.Add(Ui.Rotulo("A tua entrega"));
            _raiz.Add(Ui.Campo(_texto));
            _raiz.Add(Ui.Rotulo("Anexo (opcional)"));
            var anexos = Docente.DuasColunas(
                Ui.Botao("📷 Foto", () => EscolherAsync(camara: true), contorno: true),
                Ui.Botao("📎 Ficheiro", () => EscolherAsync(camara: false), contorno: true));
            _raiz.Add(anexos);
            if (entrega?.NomeFicheiro is { } atual && _ficheiro is null) _ficheiroLabel.Text = $"Mantém-se: {atual}";
            _raiz.Add(_ficheiroLabel);
            _raiz.Add(Ui.Botao("📤 Entregar", () => EntregarAsync(t)));
            if (_editar) _raiz.Add(Ui.Botao("Cancelar", () => { _editar = false; Construir(); return Task.CompletedTask; }, contorno: true));
        }

        private async Task EscolherAsync(bool camara)
        {
            try
            {
                FileResult? escolhido;
                if (camara)
                {
                    if (!MediaPicker.Default.IsCaptureSupported) { await DisplayAlertAsync("Sem câmara", "Este dispositivo não tem câmara disponível.", "OK"); return; }
                    escolhido = await MediaPicker.Default.CapturePhotoAsync();
                }
                else
                    escolhido = await FilePicker.Default.PickAsync(new PickOptions { PickerTitle = "Escolhe o ficheiro do trabalho" });

                if (escolhido is null) return;
                _ficheiro = escolhido;
                _ficheiroLabel.Text = $"📎 {escolhido.FileName}";
            }
            catch (PermissionException)
            {
                await DisplayAlertAsync("Sem permissão", "Dá permissão à SchoolGether nas definições do telemóvel.", "OK");
            }
            catch (Exception ex)
            {
                LogService.Aviso("Entregas", $"Não foi possível escolher o ficheiro: {ex.GetType().Name}");
                await DisplayAlertAsync("Ups", "Não foi possível abrir o ficheiro.", "OK");
            }
        }

        private async Task EntregarAsync(EscolaService.Trabalho t)
        {
            var texto = _texto.Text?.Trim() ?? string.Empty;
            var temFicheiro = _ficheiro is not null || AlunoService.EntregaDe(t.Id)?.Ficheiro is not null;
            if (texto.Length == 0 && !temFicheiro)
            {
                await DisplayAlertAsync("Entrega vazia", "Escreve alguma coisa ou anexa um ficheiro.", "OK");
                return;
            }
            if (!await DisplayAlertAsync("Entregar", $"Entregar «{t.Titulo}» ao professor?", "Entregar", "Rever")) return;

            try
            {
                await AlunoService.EntregarAsync(t.Id, texto, _ficheiro);
            }
            catch (Exception ex)
            {
                LogService.Aviso("Entregas", $"Não foi possível guardar a entrega: {ex.GetType().Name}");
                await DisplayAlertAsync("Ups", "Não foi possível guardar a entrega. Tenta outra vez.", "OK");
                return;
            }
            LembretesService.Agendar();
            _editar = false;
            _ficheiro = null;
            _texto.Text = string.Empty;
            await DisplayAlertAsync("Entregue 🎉", "O professor já pode ver o teu trabalho.", "OK");
            Construir();
        }
    }

    /// <summary>Aluno: todos os avisos da escola e da turma, com os novos destacados.</summary>
    public class AvisosAlunoPage : ContentPage
    {
        private readonly VerticalStackLayout _raiz = new();

        public AvisosAlunoPage() => Ui.Pagina("Avisos", _raiz, this);

        protected override void OnAppearing()
        {
            base.OnAppearing();
            _raiz.Clear();
            var vistosAte = AlunoService.AvisosVistosAte;
            var avisos = EscolaService.AvisosDoAluno.OrderByDescending(a => a.Quando).ToList();
            var novos = avisos.Count(a => a.Quando > vistosAte);

            _raiz.Add(Ui.Titulo("Avisos 📢"));
            _raiz.Add(Ui.Discreto(novos > 0 ? $"Tens {novos} aviso(s) novo(s)." : "Não há avisos novos."));
            if (avisos.Count == 0) _raiz.Add(Ui.Cartao(Ui.Discreto("Ainda não há avisos.")));

            foreach (var a in avisos)
            {
                var novo = a.Quando > vistosAte;
                var para = a.Turma is null ? "Toda a escola" : EscolaService.Turma(a.Turma)?.Nome ?? $"Turma {a.Turma}";
                var conteudo = new VerticalStackLayout { Spacing = 6 };
                conteudo.Add(Ui.Linha(Ui.Discreto($"{InstituicaoService.QuandoTexto(a.Quando)} · {para}"),
                    novo ? Ui.Chip("Novo", Ui.Verde.WithAlpha(0.3f)) : new Label()));
                conteudo.Add(Ui.Texto(a.Texto, 16));
                if (a.Autor is { Length: > 0 } autor) conteudo.Add(Ui.Discreto($"— {autor}"));
                var cartao = Ui.Cartao(conteudo);
                if (novo) cartao.Stroke = Ui.Verde;
                _raiz.Add(cartao);
            }

            _ = Animacoes.EntrarAsync(_raiz);
            AlunoService.MarcarAvisosVistos();
        }
    }

    /// <summary>Aluno: perguntar ao professor de uma disciplina e ver as respostas.</summary>
    [QueryProperty(nameof(TrabalhoInicial), "trabalho")]
    public class DuvidasPage : ContentPage
    {
        private readonly VerticalStackLayout _raiz = new();
        private readonly Picker _disciplina = new() { Title = "Disciplina" };
        private readonly Picker _trabalho = new() { Title = "Sobre um trabalho (opcional)" };
        private readonly Editor _texto = new() { Placeholder = "Ex.: Não percebi porque é que o ciclo while não parava…", AutoSize = EditorAutoSizeOption.TextChanges, MinimumHeightRequest = 90, MaxLength = 500 };
        private readonly VerticalStackLayout _lista = new() { Spacing = 12 };
        private readonly List<string> _disciplinas;
        private readonly List<EscolaService.Trabalho> _trabalhos;
        private bool _preenchido;

        public string TrabalhoInicial { get; set; } = string.Empty;

        public DuvidasPage()
        {
            Ui.Pagina("Dúvidas", _raiz, this);
            var turma = EscolaService.Turma("A");
            _disciplinas = (turma?.Disciplinas.Select(d => d.Nome) ?? Enumerable.Empty<string>()).Concat(TarefasService.Extras).Distinct().ToList();
            _disciplina.ItemsSource = _disciplinas;
            if (_disciplinas.Count > 0) _disciplina.SelectedIndex = 0;
            _trabalhos = EscolaService.TrabalhosDoAluno.ToList();
            _trabalho.ItemsSource = new[] { "Nenhum em particular" }.Concat(_trabalhos.Select(t => $"{t.Titulo} ({t.Disciplina})")).ToList();
            _trabalho.SelectedIndex = 0;
            _trabalho.SelectedIndexChanged += (_, _) =>
            {
                if (_trabalho.SelectedIndex > 0 && _disciplinas.IndexOf(_trabalhos[_trabalho.SelectedIndex - 1].Disciplina) is var i and >= 0)
                    _disciplina.SelectedIndex = i;
            };

            _raiz.Add(Ui.Titulo("Dúvidas ❓"));
            _raiz.Add(Ui.Discreto("Pergunta ao professor o que não percebeste. A resposta aparece aqui e no resumo da página inicial."));
            _raiz.Add(Ui.Rotulo("Disciplina"));
            _raiz.Add(Ui.Campo(_disciplina));
            _raiz.Add(Ui.Rotulo("Trabalho"));
            _raiz.Add(Ui.Campo(_trabalho));
            _raiz.Add(Ui.Rotulo("A tua dúvida"));
            _raiz.Add(Ui.Campo(_texto));
            _raiz.Add(Ui.Botao("Enviar ao professor", EnviarAsync));
            _raiz.Add(Ui.Subtitulo("As minhas dúvidas"));
            _raiz.Add(_lista);
        }

        protected override void OnAppearing()
        {
            base.OnAppearing();
            if (!_preenchido)
            {
                _preenchido = true;
                var i = _trabalhos.FindIndex(t => t.Id.ToString() == TrabalhoInicial);
                if (i >= 0) _trabalho.SelectedIndex = i + 1;
            }
            Mostrar();
            AlunoService.MarcarRespostasVistas();
        }

        private void Mostrar()
        {
            _lista.Clear();
            var minhas = AlunoService.MinhasDuvidas;
            if (minhas.Count == 0) _lista.Add(Ui.Cartao(Ui.Discreto("Ainda não fizeste perguntas.")));
            foreach (var d in minhas)
            {
                var sobre = d.TrabalhoId is { } tid && EscolaService.Trabalhos.FirstOrDefault(t => t.Id == tid) is { } t ? $" · «{t.Titulo}»" : "";
                var c = new VerticalStackLayout { Spacing = 6 };
                c.Add(Ui.Linha(Ui.Discreto($"{d.Disciplina}{sobre} · {InstituicaoService.QuandoTexto(d.Quando)}"),
                    Ui.Chip(d.Resposta is null ? "⏳ À espera" : !d.RespostaVista ? "🆕 Respondida" : "✅ Respondida")));
                c.Add(Ui.Texto($"🙋 {d.Texto}"));
                if (d.Resposta is not null)
                    c.Add(new Border
                    {
                        Padding = 12, StrokeThickness = 0, Shadow = null,
                        StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 10 },
                        BackgroundColor = Ui.Cor("Secondary", "SoftDark"),
                        Content = new VerticalStackLayout { Spacing = 2, Children = { Ui.Texto($"🧑‍🏫 {d.Resposta}"), Ui.Discreto($"{d.Professor} · {InstituicaoService.QuandoTexto(d.RespondidaEm ?? d.Quando)}") } }
                    });
                _lista.Add(Ui.Cartao(c));
            }
        }

        private async Task EnviarAsync()
        {
            var texto = _texto.Text?.Trim() ?? "";
            if (texto.Length < 5) { await DisplayAlertAsync("Dúvida vazia", "Escreve a tua dúvida (pelo menos algumas palavras).", "OK"); return; }
            if (_disciplina.SelectedIndex < 0) { await DisplayAlertAsync("Disciplina", "Escolhe a disciplina.", "OK"); return; }
            var trabalho = _trabalho.SelectedIndex > 0 ? _trabalhos[_trabalho.SelectedIndex - 1].Id : (int?)null;
            AlunoService.Perguntar(_disciplinas[_disciplina.SelectedIndex], texto, trabalho);
            _texto.Text = string.Empty;
            await DisplayAlertAsync("Enviada", "O professor vai ver a tua dúvida. Avisamos-te quando responder.", "OK");
            Mostrar();
        }
    }

    /// <summary>Docente: dúvidas dos alunos nas suas disciplinas, para responder.</summary>
    public class DuvidasDocentePage : ContentPage
    {
        private readonly VerticalStackLayout _raiz = new();

        public DuvidasDocentePage() => Ui.Pagina("Dúvidas dos alunos", _raiz, this);

        protected override void OnAppearing()
        {
            base.OnAppearing();
            Construir();
            _ = Animacoes.EntrarAsync(_raiz);
        }

        private void Construir()
        {
            _raiz.Clear();
            var duvidas = AlunoService.DuvidasDoDocente();
            var porResponder = duvidas.Count(d => d.Resposta is null);
            _raiz.Add(Ui.Titulo("Dúvidas dos alunos ❓"));
            _raiz.Add(Ui.Discreto(porResponder == 0 ? "Não há dúvidas por responder. ✅" : $"{porResponder} por responder."));
            if (duvidas.Count == 0) _raiz.Add(Ui.Cartao(Ui.Discreto("Os alunos ainda não fizeram perguntas.")));

            foreach (var d in duvidas)
            {
                var id = d.Id;
                var sobre = d.TrabalhoId is { } tid && EscolaService.Trabalhos.FirstOrDefault(t => t.Id == tid) is { } t ? $" · «{t.Titulo}»" : "";
                var c = new VerticalStackLayout { Spacing = 6 };
                c.Add(Ui.Discreto($"{d.Aluno} · {d.Disciplina}{sobre} · {InstituicaoService.QuandoTexto(d.Quando)}"));
                c.Add(Ui.Texto($"🙋 {d.Texto}", 16));
                if (d.Resposta is not null) c.Add(Ui.Discreto($"A tua resposta: {d.Resposta}"));
                c.Add(Ui.Botao(d.Resposta is null ? "Responder" : "Mudar resposta", async () =>
                {
                    var resposta = await DisplayPromptAsync($"Responder a {d.Aluno}", d.Texto, "Enviar", "Cancelar", maxLength: 500, initialValue: d.Resposta ?? "");
                    if (string.IsNullOrWhiteSpace(resposta)) return;
                    AlunoService.Responder(id, resposta, EscolaService.NomeDocenteAtual);
                    Construir();
                }, contorno: d.Resposta is not null));
                _raiz.Add(Ui.Cartao(c));
            }
        }
    }
}
