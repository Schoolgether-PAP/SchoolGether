using schoolgether.Controls;
using schoolgether.Services;

namespace schoolgether.Pages
{
    /// <summary>Qualquer conta da escola: pedir ajuda ao suporte e acompanhar a conversa.</summary>
    public class PedidosAjudaPage : ContentPage
    {
        private readonly VerticalStackLayout _raiz = new();

        public PedidosAjudaPage() => Ui.Pagina("Pedir ajuda", _raiz, this);

        protected override void OnAppearing()
        {
            base.OnAppearing();
            Construir();
            AjudaService.MarcarVistos();
            _ = Animacoes.EntrarAsync(_raiz);
        }

        private void Construir()
        {
            _raiz.Clear();
            _raiz.Add(Ui.Titulo("Pedir ajuda 🙋"));
            _raiz.Add(Ui.Discreto("Escreve à equipa SchoolGether. A resposta aparece aqui e no menu. Nunca escrevas a tua palavra-passe num pedido."));

            var categoria = new Picker { Title = "Assunto", ItemsSource = AjudaService.Categorias, SelectedIndex = 0 };
            var texto = new Editor { Placeholder = "O que aconteceu? O que estavas a tentar fazer?", AutoSize = EditorAutoSizeOption.TextChanges, MinimumHeightRequest = 100, MaxLength = 600 };
            var tecnica = new CheckBox { IsChecked = true, VerticalOptions = LayoutOptions.Center };
            var linhaTecnica = new HorizontalStackLayout { Spacing = 4, Children = { tecnica, new Label { Text = "Juntar informação técnica (modelo, versão e últimos erros)", FontSize = 14, VerticalOptions = LayoutOptions.Center, LineBreakMode = LineBreakMode.WordWrap, MaximumWidthRequest = 280 } } };
            SemanticProperties.SetDescription(tecnica, "Juntar informação técnica ao pedido");

            _raiz.Add(Ui.Cartao(new VerticalStackLayout
            {
                Spacing = 8,
                Children =
                {
                    Ui.Subtitulo("Novo pedido"),
                    Ui.Rotulo("Assunto"), Ui.Campo(categoria),
                    Ui.Rotulo("Descrição"), Ui.Campo(texto),
                    linhaTecnica,
                    Ui.Botao("📨 Enviar ao suporte", async () =>
                    {
                        if (string.IsNullOrWhiteSpace(texto.Text) || texto.Text.Trim().Length < 10)
                        {
                            await DisplayAlertAsync("Falta a descrição", "Explica o problema em pelo menos uma frase.", "OK");
                            return;
                        }
                        var p = AjudaService.Criar(AjudaService.Categorias[Math.Max(0, categoria.SelectedIndex)], texto.Text, tecnica.IsChecked);
                        await DisplayAlertAsync("Pedido enviado", $"O pedido n.º {p.Id} foi enviado. Vais ver a resposta aqui.", "OK");
                        Construir();
                    })
                }
            }));

            var meus = AjudaService.Meus;
            _raiz.Add(Ui.Subtitulo("Os meus pedidos"));
            if (meus.Count == 0) _raiz.Add(Ui.Cartao(Ui.Discreto("Ainda não fizeste pedidos de ajuda.")));
            foreach (var p in meus) _raiz.Add(Cartao(p));
        }

        private View Cartao(PedidoAjuda p)
        {
            var caixa = new VerticalStackLayout { Spacing = 8 };
            caixa.Add(Ui.Linha(Ui.Texto($"#{p.Id} · {p.Categoria}", 16), Ui.Chip(AjudaService.Estado(p), p.Estado == EstadoPedido.Respondido ? Ui.Verde.WithAlpha(0.3f) : null)));
            foreach (var m in p.Mensagens)
                caixa.Add(Mensagem(m));
            var id = p.Id;
            if (p.Estado != EstadoPedido.Fechado)
            {
                caixa.Add(Docente.DuasColunas(
                    Ui.Botao("Responder", async () =>
                    {
                        var r = await DisplayPromptAsync($"Pedido n.º {id}", "A tua mensagem para o suporte", "Enviar", "Cancelar", maxLength: 600);
                        if (string.IsNullOrWhiteSpace(r)) return;
                        AjudaService.Escrever(id, r, doSuporte: false);
                        Construir();
                    }, contorno: true),
                    Ui.Botao("✅ Resolvido", () => { AjudaService.Fechar(id); Construir(); return Task.CompletedTask; }, contorno: true)));
            }
            else
                caixa.Add(Ui.Botao("Reabrir pedido", () => { AjudaService.Fechar(id, false); Construir(); return Task.CompletedTask; }, contorno: true));
            return Ui.Cartao(caixa);
        }

        /// <summary>Uma mensagem da conversa (do suporte com fundo de destaque). Também usada no painel do suporte.</summary>
        public static View Mensagem(MensagemAjuda m) => new Border
        {
            Padding = new Thickness(12, 8),
            StrokeThickness = 0,
            Shadow = null,
            StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 12 },
            BackgroundColor = m.DoSuporte ? Ui.Verde.WithAlpha(0.15f) : Ui.Cor("Gray100", "SoftDark"),
            Content = new VerticalStackLayout
            {
                Spacing = 2,
                Children =
                {
                    Ui.Texto(m.Texto, 14),
                    Ui.Discreto($"{(m.DoSuporte ? "🛟 " : "")}{m.De} · {InstituicaoService.QuandoTexto(m.Quando)}")
                }
            }
        };
    }

    /// <summary>Instituição: desempenho da escola — entregas, médias e alunos que precisam de atenção, por turma, disciplina e professor.</summary>
    public class DesempenhoEscolaPage : ContentPage
    {
        private readonly VerticalStackLayout _raiz = new();

        public DesempenhoEscolaPage() => Ui.Pagina("Desempenho da escola", _raiz, this);

        protected override void OnAppearing()
        {
            base.OnAppearing();
            Construir();
            _ = Animacoes.EntrarAsync(_raiz);
        }

        private record LinhaTurma(Models.Turma Turma, List<AlunoResumo> Alunos, List<(EscolaService.Trabalho Trabalho, List<EntregaAluno> Entregas)> Dados)
        {
            public int Esperadas => Dados.Sum(d => d.Entregas.Count);
            public int Entregues => Dados.Sum(d => d.Entregas.Count(e => e.Entregou));
            public int PorCorrigir => Dados.Sum(d => d.Entregas.Count(e => e.Entregou && e.Nota is null));
            public double? Media => Regras.Media(Dados.SelectMany(d => d.Entregas).Where(e => e.Nota is not null).Select(e => e.Nota!.Value));
            public int EmRisco => Alunos.Count(a => a.EmRisco);
        }

        private static string Trabalhos(int n) => n == 1 ? "1 trabalho" : $"{n} trabalhos";

        private static Label NotaGrande(double? media) => new()
        {
            Text = Docente.Nota(media), FontSize = 20, FontFamily = "OpenSansSemibold", FontAttributes = FontAttributes.Bold,
            TextColor = Docente.CorNota(media), VerticalOptions = LayoutOptions.Center
        };

        private static List<LinhaTurma> Calcular() =>
            EscolaService.Turmas.Select(t => new LinhaTurma(t, ProfessorService.ResumoDaTurma(t.Id, todasDisciplinas: true), ProfessorService.EntregasDaTurma(t.Id, todasDisciplinas: true))).ToList();

        private void Construir()
        {
            _raiz.Clear();
            var turmas = Calcular();
            var esperadas = turmas.Sum(t => t.Esperadas);
            var entregues = turmas.Sum(t => t.Entregues);
            var notas = turmas.SelectMany(t => t.Dados).SelectMany(d => d.Entregas).Where(e => e.Nota is not null).Select(e => e.Nota!.Value).ToList();
            var risco = turmas.SelectMany(t => t.Alunos).Where(a => a.EmRisco).ToList();

            _raiz.Add(Ui.Titulo("Desempenho da escola"));
            _raiz.Add(Ui.Discreto($"{EscolaService.Instituicao} · ano letivo {EscolaService.AnoLetivoAtual} · todos os trabalhos de todas as disciplinas"));

            var numeros = new Grid { ColumnDefinitions = { new(GridLength.Star), new(GridLength.Star) }, RowDefinitions = { new(GridLength.Auto), new(GridLength.Auto) }, ColumnSpacing = 8, RowSpacing = 8 };
            numeros.Add(Ui.Numero(Regras.Media(notas) is { } m ? Regras.Formatar(m) : "–", "média das notas"), 0, 0);
            numeros.Add(Ui.Numero($"{Regras.Percentagem(entregues, esperadas)}%", "trabalhos entregues"), 1, 0);
            numeros.Add(Ui.Numero(risco.Count.ToString(), "alunos em risco"), 0, 1);
            numeros.Add(Ui.Numero(turmas.Sum(t => t.PorCorrigir).ToString(), "por corrigir"), 1, 1);
            _raiz.Add(numeros);

            // por turma
            var porTurma = new VerticalStackLayout { Spacing = 14, Children = { Ui.Subtitulo("Por turma") } };
            foreach (var t in turmas)
            {
                var pct = Regras.Percentagem(t.Entregues, t.Esperadas);
                var barra = new ProgressBar { Progress = 0, ProgressColor = pct >= 80 ? Ui.Verde : pct >= 60 ? Color.FromArgb("#FFC107") : Ui.Vermelho };
                porTurma.Add(new VerticalStackLayout
                {
                    Spacing = 4,
                    Children =
                    {
                        Ui.Linha(Ui.Texto($"{t.Turma.Nome} · {t.Turma.Ano}", 16), NotaGrande(t.Media)),
                        barra,
                        Ui.Discreto(t.Dados.Count == 0
                            ? $"{t.Alunos.Count} alunos · ainda sem trabalhos"
                            : $"{t.Alunos.Count} alunos · {pct}% entregues · {Trabalhos(t.Dados.Count)} · {t.EmRisco} em risco · {t.PorCorrigir} por corrigir")
                    }
                });
                _ = barra.ProgressTo(pct / 100.0, 700, Easing.CubicOut);
            }
            _raiz.Add(Ui.Cartao(porTurma));

            // por disciplina
            var disciplinas = turmas.SelectMany(t => t.Dados).GroupBy(d => d.Trabalho.Disciplina)
                .Select(g => (Nome: g.Key,
                    Media: Regras.Media(g.SelectMany(d => d.Entregas).Where(e => e.Nota is not null).Select(e => e.Nota!.Value)),
                    Pct: Regras.Percentagem(g.Sum(d => d.Entregas.Count(e => e.Entregou)), g.Sum(d => d.Entregas.Count))))
                .OrderBy(d => d.Media ?? 99).ToList();
            var porDisc = new VerticalStackLayout { Spacing = 10, Children = { Ui.Subtitulo("Por disciplina"), Ui.Discreto("Da média mais baixa para a mais alta.") } };
            foreach (var d in disciplinas)
                porDisc.Add(Ui.Linha(new VerticalStackLayout { Children = { Ui.Texto(d.Nome), Ui.Discreto($"{d.Pct}% entregues") } }, NotaGrande(d.Media)));
            _raiz.Add(Ui.Cartao(porDisc));

            // por professor: o que falta corrigir
            var porProf = new VerticalStackLayout { Spacing = 10, Children = { Ui.Subtitulo("Correções por professor") } };
            var professores = EscolaService.Turmas.SelectMany(t => t.Disciplinas.Select(d => (t.Id, d.Nome, d.Professor))).ToList();
            const string SemProfessor = "Por atribuir";
            foreach (var g in professores.Where(p => p.Professor != SemProfessor).GroupBy(p => p.Professor).OrderBy(g => g.Key))
            {
                var dados = turmas.SelectMany(t => t.Dados).Where(d => g.Any(p => p.Id == d.Trabalho.TurmaId && p.Nome == d.Trabalho.Disciplina)).ToList();
                var falta = dados.Sum(d => d.Entregas.Count(e => e.Entregou && e.Nota is null));
                porProf.Add(Ui.Linha(
                    new VerticalStackLayout { Children = { Ui.Texto(EscolaService.Mostrar(g.Key)), Ui.Discreto($"{string.Join(", ", g.Select(p => p.Nome).Distinct())} · {Trabalhos(dados.Count)}") } },
                    Ui.Chip(dados.Count == 0 ? "Sem trabalhos" : falta == 0 ? "Em dia ✅" : $"{falta} por corrigir", falta > 10 ? Ui.Vermelho.WithAlpha(0.25f) : null)));
            }
            foreach (var p in professores.Where(p => p.Professor == SemProfessor))
                porProf.Add(Ui.Linha(Ui.Texto($"⚠️ {p.Nome} · {EscolaService.Turma(p.Id)?.Nome}"), Ui.Chip("Sem professor", Ui.Vermelho.WithAlpha(0.25f))));
            _raiz.Add(Ui.Cartao(porProf));

            // alunos em risco
            var lista = new VerticalStackLayout { Spacing = 0, Children = { Ui.Linha(Ui.Subtitulo("Alunos que precisam de atenção"), Ui.Chip(risco.Count.ToString())) } };
            lista.Add(Ui.Discreto("Média negativa ou 2 ou mais trabalhos em falta. Toca para ver o detalhe."));
            if (risco.Count == 0) lista.Add(Ui.Discreto("Nenhum aluno em risco. 🎉"));
            foreach (var a in risco.OrderBy(a => a.Media ?? 99).Take(15))
            {
                var aluno = a;
                var linha = Docente.LinhaAluno(a, abrirFicha: false);
                linha.GestureRecognizers.Add(new TapGestureRecognizer
                {
                    Command = new Command(async () => await DisplayAlertAsync(aluno.Nome,
                        $"{EscolaService.Turma(aluno.TurmaId)?.Nome}\nMédia: {(aluno.Media is { } m ? Regras.Formatar(m) : "sem notas")}\n" +
                        $"Entregou {aluno.Entregues} de {aluno.Total} trabalhos · {aluno.EmFalta} em falta\n\nFala com o diretor de turma e com os professores das disciplinas.", "OK"))
                });
                lista.Add(linha);
            }
            if (risco.Count > 15) lista.Add(Ui.Discreto($"… e mais {risco.Count - 15}. Exporta o resumo para ver todos."));
            _raiz.Add(Ui.Cartao(lista));

            _raiz.Add(Ui.Botao("📤 Exportar resumo (CSV)", () => ExportarAsync(turmas)));
            _raiz.Add(Ui.Discreto("Na demonstração, as entregas dos outros alunos são simuladas; só a conta de aluno de exemplo tem dados reais."));
        }

        private async Task ExportarAsync(List<LinhaTurma> turmas)
        {
            var linhas = new List<IEnumerable<string?>> { new[] { "Turma", "Aluno", "Email", "Média", "Entregues", "Trabalhos", "Em falta", "Em risco" } };
            foreach (var t in turmas)
                foreach (var a in t.Alunos)
                    linhas.Add(new[] { t.Turma.Nome, a.Nome, a.Email, a.Media is { } m ? Regras.Formatar(m) : "", a.Entregues.ToString(), a.Total.ToString(), a.EmFalta.ToString(), a.EmRisco ? "Sim" : "Não" });
            try
            {
                var caminho = Path.Combine(FileSystem.CacheDirectory, $"desempenho-{DateTime.Now:yyyyMMdd}.csv");
                await File.WriteAllTextAsync(caminho, Regras.Csv(linhas), new System.Text.UTF8Encoding(true));
                await Share.Default.RequestAsync(new ShareFileRequest { Title = "Desempenho da escola", File = new ShareFile(caminho) });
            }
            catch (Exception ex)
            {
                LogService.Aviso("Desempenho", $"Não foi possível exportar: {ex.GetType().Name}");
                await DisplayAlertAsync("Ups", "Não foi possível exportar o resumo.", "OK");
            }
        }
    }

    /// <summary>Aviso de privacidade. Aberto do menu, ou depois de entrar quando ainda não foi aceite (modo «aceitar»).</summary>
    [QueryProperty(nameof(Modo), "modo")]
    public class PrivacidadePage : ContentPage
    {
        private readonly VerticalStackLayout _raiz = new();
        private bool _aceitar;

        public PrivacidadePage() => Ui.Pagina("Privacidade", _raiz, this);

        public string Modo { set => _aceitar = value == "aceitar"; }

        protected override void OnAppearing()
        {
            base.OnAppearing();
            // enquanto não aceita, não há «voltar»: ou aceita ou sai
            Shell.SetBackButtonBehavior(this, new BackButtonBehavior { IsVisible = !_aceitar, IsEnabled = !_aceitar });
            Construir();
        }

        protected override bool OnBackButtonPressed() => _aceitar || base.OnBackButtonPressed();

        private static View Seccao(string titulo, params string[] pontos)
        {
            var c = new VerticalStackLayout { Spacing = 6, Children = { Ui.Subtitulo(titulo) } };
            foreach (var p in pontos) c.Add(Ui.Texto($"• {p}", 14));
            return Ui.Cartao(c);
        }

        private void Construir()
        {
            _raiz.Clear();
            var conta = SessionService.Current;
            _raiz.Add(Ui.Titulo("Privacidade 🔒"));
            _raiz.Add(Ui.Discreto($"Aviso de privacidade · versão {PrivacidadeService.Versao}"));
            if (_aceitar)
                _raiz.Add(Ui.Cartao(Ui.Texto("Antes de continuar, lê como a SchoolGether trata os teus dados. É curto. 🙂", 15)));

            _raiz.Add(Seccao("Quem trata os dados",
                $"A escola ({EscolaService.Instituicao}) é a responsável pelos dados escolares: turmas, trabalhos, notas e avisos.",
                "A SchoolGether trata esses dados por conta da escola, só para a app funcionar."));
            _raiz.Add(Seccao("Que dados usamos",
                "Nome, email, papel (aluno, docente, instituição) e turma.",
                "O teu trabalho na app: respostas, entregas, notas, objetivos, dúvidas, mensagens e pedidos de ajuda.",
                "Foto, estado e mensagem do perfil, só se os quiseres pôr.",
                "Registos técnicos (erros e navegação), sem palavras-passe nem conteúdos."));
            _raiz.Add(Seccao("Para quê",
                "Mostrar os trabalhos, os materiais, o calendário e o teu progresso.",
                "Permitir que os professores corrijam, respondam às dúvidas e falem contigo no chat.",
                "Resolver problemas quando pedes ajuda ao suporte.",
                "Nunca para publicidade, nem vendidos a ninguém."));
            _raiz.Add(Seccao("Onde e por quanto tempo",
                "Neste dispositivo, cifrados (AES-256), com a chave guardada no cofre do sistema.",
                "No servidor da escola, quando a conta é da API. A palavra-passe nunca é guardada na app.",
                "Enquanto fores da escola. No fim, a escola apaga ou entrega-te os dados."));
            _raiz.Add(Seccao("Os teus direitos",
                "Ver e levar os teus dados: «Exportar os meus dados», aqui em baixo.",
                "Apagar os teus dados deste dispositivo: «Apagar os meus dados», aqui em baixo.",
                "Corrigir ou apagar dados da escola: pede à secretaria ou ao encarregado de proteção de dados da escola.",
                "Apresentar queixa à CNPD (Comissão Nacional de Proteção de Dados)."));
            if (conta?.Role == "aluno")
                _raiz.Add(Seccao("Alunos com menos de 13 anos",
                    $"Abaixo dos {PrivacidadeService.IdadeConsentimento} anos, o consentimento é dado pelo encarregado de educação (Lei 58/2019), normalmente na matrícula.",
                    "Se tens dúvidas, fala com o teu diretor de turma."));

            if (_aceitar)
            {
                _raiz.Add(Ui.Botao("✅ Li e aceito", async () =>
                {
                    PrivacidadeService.Aceitar();
                    await Shell.Current.GoToAsync("..");
                }));
                _raiz.Add(Ui.Botao("Não aceito e quero sair", async () =>
                {
                    SessionService.Clear();
                    await Shell.Current.GoToAsync("//Login");
                }, contorno: true));
                return;
            }

            _raiz.Add(Ui.Discreto(PrivacidadeService.AceiteEm is { } quando ? $"Aceitaste este aviso a {quando:dd/MM/yyyy 'às' HH:mm}." : "Ainda não aceitaste este aviso."));
            _raiz.Add(Ui.Subtitulo("Os meus dados"));
            _raiz.Add(Ui.Botao("📦 Exportar os meus dados (JSON)", async () =>
            {
                try { await PrivacidadeService.ExportarAsync(); }
                catch (Exception ex)
                {
                    LogService.Aviso("Privacidade", $"Exportação falhou: {ex.GetType().Name}");
                    await DisplayAlertAsync("Ups", "Não foi possível exportar os dados.", "OK");
                }
            }, contorno: true));
            _raiz.Add(Ui.Botao("🗑️ Apagar os meus dados deste dispositivo", async () =>
            {
                var oQue = conta?.Role == "aluno"
                    ? "as tuas respostas, entregas (e ficheiros), rascunhos, objetivos, dúvidas, mensagens e o perfil"
                    : "a foto, o estado e a mensagem do perfil";
                if (!await DisplayAlertAsync("Apagar os meus dados", $"Vai apagar deste dispositivo {oQue}. Não dá para desfazer, e a sessão termina.\n\nOs dados da escola (pautas, avisos, trabalhos publicados) só a escola pode apagar.", "Apagar", "Cancelar"))
                    return;
                PrivacidadeService.ApagarDestaConta();
                await DisplayAlertAsync("Apagado", "Os teus dados foram apagados deste dispositivo.", "OK");
                await Shell.Current.GoToAsync("//Login");
            }, contorno: true));
        }
    }
}
