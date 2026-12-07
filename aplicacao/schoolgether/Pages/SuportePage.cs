using schoolgether.Controls;
using schoolgether.Services;

namespace schoolgether.Pages
{
    /// <summary>Equipa SchoolGether: clientes, acesso assistido, finanças, promoções, opiniões e registos técnicos.</summary>
    public class SuportePage : ContentPage
    {
        private readonly AppHeader _header = new();
        private readonly VerticalStackLayout _raiz = new() { Padding = new Thickness(20, 20), Spacing = 14 };
        private string _separador = "Pedidos";
        private string _nivelLog = "Todos";
        private static readonly string[] Separadores = { "Pedidos", "Clientes", "Finanças", "Promoções", "Opiniões", "Logs" };

        public SuportePage()
        {
            Title = "Suporte";
            Shell.SetNavBarIsVisible(this, false);
            var grelha = new Grid { RowDefinitions = { new(GridLength.Auto), new(GridLength.Star) } };
            grelha.Add(_header, 0, 0);
            grelha.Add(new ScrollView { Content = _raiz }, 0, 1);
            Content = grelha;
        }

        protected override void OnAppearing()
        {
            base.OnAppearing();
            _header.Atualizar();
            Construir();
        }

        private void Construir()
        {
            _raiz.Clear();
            _raiz.Add(Ui.Discreto("Equipa SchoolGether"));
            _raiz.Add(Ui.Titulo("Painel de suporte"));

            var seg = new HorizontalStackLayout { Spacing = 8 };
            foreach (var s in Separadores)
            {
                var abertos = s == "Pedidos" ? AjudaService.PorResponder : 0;
                var b = new Button { Text = abertos > 0 ? $"{s} ({abertos})" : s, FontSize = 13, Padding = new Thickness(14, 6), StyleClass = new[] { s == _separador ? "SegmentoAtivo" : "SegmentoInativo" } };
                b.Clicked += (_, _) => { _separador = s; Construir(); };
                seg.Add(b);
            }
            _raiz.Add(new ScrollView { Orientation = ScrollOrientation.Horizontal, Content = seg });

            var corpo = new VerticalStackLayout { Spacing = 14 };
            switch (_separador)
            {
                case "Pedidos": Pedidos(corpo); break;
                case "Clientes": Clientes(corpo); break;
                case "Finanças": Financas(corpo); break;
                case "Promoções": Promocoes(corpo); break;
                case "Opiniões": Opinioes(corpo); break;
                default: Logs(corpo); break;
            }
            _raiz.Add(corpo);
            _ = Animacoes.EntrarAsync(corpo);
        }

        private string _filtroPedidos = "Por responder";

        private void Pedidos(VerticalStackLayout c)
        {
            var todos = AjudaService.Todos;
            var numeros = new Grid { ColumnDefinitions = { new(GridLength.Star), new(GridLength.Star), new(GridLength.Star) }, ColumnSpacing = 8 };
            numeros.Add(Ui.Numero(todos.Count(p => p.Estado == EstadoPedido.Aberto).ToString(), "por responder"), 0);
            numeros.Add(Ui.Numero(todos.Count(p => p.Estado == EstadoPedido.Respondido).ToString(), "respondidos"), 1);
            numeros.Add(Ui.Numero(todos.Count(p => p.Estado == EstadoPedido.Fechado).ToString(), "resolvidos"), 2);
            c.Add(numeros);

            var filtros = new HorizontalStackLayout { Spacing = 8 };
            foreach (var f in new[] { "Por responder", "Todos" })
            {
                var b = new Button { Text = f, FontSize = 12, Padding = new Thickness(12, 4), StyleClass = new[] { f == _filtroPedidos ? "SegmentoAtivo" : "SegmentoInativo" } };
                b.Clicked += (_, _) => { _filtroPedidos = f; Construir(); };
                filtros.Add(b);
            }
            c.Add(filtros);

            var lista = todos.Where(p => _filtroPedidos == "Todos" || p.Estado == EstadoPedido.Aberto).ToList();
            if (lista.Count == 0) c.Add(Ui.Cartao(Ui.Discreto(_filtroPedidos == "Todos" ? "Ainda não há pedidos de ajuda." : "Nenhum pedido à espera. ✅")));
            foreach (var p in lista)
            {
                var caixa = new VerticalStackLayout { Spacing = 8 };
                caixa.Add(Ui.Linha(Ui.Texto($"#{p.Id} · {p.Categoria}", 16), Ui.Chip(AjudaService.Estado(p), p.Estado == EstadoPedido.Aberto ? Ui.Vermelho.WithAlpha(0.25f) : null)));
                caixa.Add(Ui.Discreto($"{p.Autor} · {p.Papel} · {p.Escola} · {p.Criado:dd/MM HH:mm}"));
                foreach (var m in p.Mensagens) caixa.Add(Pages.PedidosAjudaPage.Mensagem(m));
                if (p.InfoTecnica is { } info)
                    caixa.Add(new Label { Text = info, FontSize = 11, FontFamily = "monospace", Style = Ui.Estilo("Muted") });
                var id = p.Id;
                if (p.Estado != EstadoPedido.Fechado)
                    caixa.Add(Pages.Docente.DuasColunas(
                        Ui.Botao("Responder", async () =>
                        {
                            var r = await DisplayPromptAsync($"Pedido n.º {id}", "Resposta para a pessoa", "Enviar", "Cancelar", maxLength: 600);
                            if (string.IsNullOrWhiteSpace(r)) return;
                            AjudaService.Escrever(id, r, doSuporte: true);
                            LogService.Info("Suporte", $"Respondeu ao pedido #{id}");
                            Construir();
                        }),
                        Ui.Botao("Fechar", () => { AjudaService.Fechar(id); Construir(); return Task.CompletedTask; }, contorno: true)));
                c.Add(Ui.Cartao(caixa));
            }
        }

        private void Clientes(VerticalStackLayout c)
        {
            var clientes = PlataformaService.Clientes;
            var numeros = new Grid { ColumnDefinitions = { new(GridLength.Star), new(GridLength.Star), new(GridLength.Star) }, ColumnSpacing = 8 };
            numeros.Add(Ui.Numero(clientes.Count.ToString(), "escolas"), 0);
            numeros.Add(Ui.Numero(clientes.Sum(x => x.ContasUsadas).ToString(), "contas"), 1);
            numeros.Add(Ui.Numero($"{PlataformaService.AvaliacoesPlataforma.Average(a => a.Estrelas).ToString("0.0", EscolaService.Pt)}★", "satisfação"), 2);
            c.Add(numeros);

            foreach (var cl in clientes)
            {
                var conteudo = new VerticalStackLayout
                {
                    Spacing = 6,
                    Children =
                    {
                        Ui.Linha(Ui.Subtitulo(cl.Nome), Ui.Chip(cl.Plano)),
                        Ui.Discreto($"{cl.Cidade} · {cl.ContasUsadas} contas · cliente desde {cl.Desde:MM/yyyy}")
                    }
                };
                if (cl.Real)
                {
                    var ate = PlataformaService.AcessoSuporteAte;
                    conteudo.Add(ate is null
                        ? Ui.Chip("🔒 Acesso assistido não autorizado pela escola").Also(x => x.HorizontalOptions = LayoutOptions.Start)
                        : Ui.Chip($"🔓 Autorizado até {ate:dd/MM HH:mm}", Ui.Verde.WithAlpha(0.3f)).Also(x => x.HorizontalOptions = LayoutOptions.Start));
                    conteudo.Add(Ui.Botao("🛟 Entrar no painel da escola", async () =>
                    {
                        if (PlataformaService.AcessoSuporteAte is null)
                        {
                            await DisplayAlertAsync("Sem autorização", "A escola tem de autorizar primeiro (Menu ☰ › Suporte e opinião). Sem autorização o suporte não entra.", "OK");
                            return;
                        }
                        if (!await DisplayAlertAsync("Acesso assistido", $"Entrar no painel de {cl.Nome}? A escola vê este acesso no registo.", "Entrar", "Cancelar")) return;
                        PlataformaService.EntrarComoCliente();
                        await Shell.Current.GoToAsync("//Painel");
                    }, contorno: PlataformaService.AcessoSuporteAte is null));
                    var sancao = PlataformaService.Sancoes.Count(s => s.Ativa);
                    if (sancao > 0) conteudo.Add(Ui.Discreto($"⚠️ {sancao} sanções ativas aplicadas pela escola"));
                }
                c.Add(Ui.Cartao(conteudo));
            }
        }

        private void Financas(VerticalStackLayout c)
        {
            c.Add(Ui.Chip("Relatório fictício para demonstração").Also(x => x.HorizontalOptions = LayoutOptions.Start));
            var mensal = PlataformaService.ReceitaMensal;
            var numeros = new Grid { ColumnDefinitions = { new(GridLength.Star), new(GridLength.Star) }, ColumnSpacing = 8 };
            numeros.Add(Ui.Numero($"{mensal:0} €", "receita mensal"), 0);
            numeros.Add(Ui.Numero($"{mensal * 12:0} €", "previsão anual"), 1);
            c.Add(numeros);

            // receita por mês (barras)
            var meses = PlataformaService.ReceitaPorMes();
            var max = Math.Max(1, meses.Max(m => m.Valor));
            var grafico = new Grid { HeightRequest = 160, ColumnSpacing = 10 };
            for (var i = 0; i < meses.Count; i++)
            {
                var (mes, valor) = meses[i];
                grafico.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
                var barra = new BoxView { Color = i == meses.Count - 1 ? Ui.Verde : Ui.Verde.WithAlpha(0.5f), CornerRadius = new CornerRadius(6, 6, 0, 0), VerticalOptions = LayoutOptions.End, HeightRequest = 0 };
                var col = new Grid { RowDefinitions = { new(GridLength.Auto), new(GridLength.Star), new(GridLength.Auto) } };
                col.Add(new Label { Text = $"{valor:0}", FontSize = 10, HorizontalOptions = LayoutOptions.Center }, 0, 0);
                col.Add(barra, 0, 1);
                col.Add(new Label { Text = mes, FontSize = 11, Style = Ui.Estilo("Muted"), HorizontalOptions = LayoutOptions.Center }, 0, 2);
                grafico.Add(col, i, 0);
                var alvo = (double)(110 * valor / max);
                barra.Animate($"r{i}", v => barra.HeightRequest = v, 0, alvo, 16, (uint)(500 + i * 70), Easing.CubicOut);
            }
            c.Add(Ui.Cartao(new VerticalStackLayout { Spacing = 10, Children = { Ui.Subtitulo("Receita por mês (€)"), grafico } }));

            // por plano
            var porPlano = new VerticalStackLayout { Spacing = 10, Children = { Ui.Subtitulo("Por plano") } };
            foreach (var g in PlataformaService.Clientes.GroupBy(x => x.Plano).OrderByDescending(g => PlataformaService.PrecoDe(g.Key)))
            {
                var valor = g.Count() * PlataformaService.PrecoDe(g.Key);
                var barra = new ProgressBar { Progress = 0, ProgressColor = Ui.Verde };
                porPlano.Add(new VerticalStackLayout { Spacing = 4, Children = { Ui.Linha(Ui.Texto($"{g.Key} · {g.Count()} escolas", 15), new Label { Text = $"{valor:0} €", FontFamily = "OpenSansSemibold" }), barra } });
                _ = barra.ProgressTo((double)(valor / mensal), 700, Easing.CubicOut);
            }
            c.Add(Ui.Cartao(porPlano));

            // descontos dados
            var descontos = PlataformaService.Faturas.Sum(f => f.Desconto);
            c.Add(Ui.Cartao(new VerticalStackLayout
            {
                Spacing = 6,
                Children =
                {
                    Ui.Subtitulo("Faturação da Escola de Exemplo"),
                    Ui.Texto($"{PlataformaService.Faturas.Count} faturas · {PlataformaService.Faturas.Sum(f => f.Total):0.00} € faturados · {descontos:0.00} € em descontos", 14),
                    Ui.Discreto($"Plano atual: {PlataformaService.PlanoAtual.Nome}" + (PlataformaService.PromocaoAplicada is { } p ? $" · promoção {p.Codigo}" : ""))
                }
            }));
        }

        private void Promocoes(VerticalStackLayout c)
        {
            var titulo = new Entry { Placeholder = "Ex.: Regresso às aulas" };
            var codigo = new Entry { Placeholder = "Ex.: ESCOLA10", MaxLength = 12 };
            var perc = new Stepper(5, 50, 15, 5);
            var percLabel = Ui.Texto("15%");
            perc.ValueChanged += (_, e) => percLabel.Text = $"{e.NewValue:0}%";
            var alvos = new List<string> { PlataformaService.TodosClientes };
            alvos.AddRange(PlataformaService.Clientes.Select(x => x.Nome));
            var alvo = new Picker { ItemsSource = alvos, SelectedIndex = 0 };
            var validade = new DatePicker { Date = DateTime.Today.AddMonths(1), MinimumDate = DateTime.Today };
            var descricao = new Entry { Placeholder = "Descrição curta da oferta" };

            c.Add(Ui.Cartao(new VerticalStackLayout
            {
                Spacing = 8,
                Children =
                {
                    Ui.Subtitulo("Nova promoção"),
                    Ui.Rotulo("Título"), Ui.Campo(titulo),
                    Ui.Rotulo("Código"), Ui.Campo(codigo),
                    Ui.Rotulo("Desconto"), Ui.Linha(percLabel, perc),
                    Ui.Rotulo("Para quem"), Ui.Campo(alvo),
                    Ui.Discreto("\"Todos os clientes\" é uma oferta geral; escolher uma escola torna-a individual."),
                    Ui.Rotulo("Válida até"), Ui.Campo(validade),
                    Ui.Rotulo("Descrição"), Ui.Campo(descricao),
                    Ui.Botao("Criar promoção", async () =>
                    {
                        var cod = codigo.Text?.Trim().ToUpperInvariant() ?? "";
                        if (string.IsNullOrWhiteSpace(titulo.Text) || cod.Length < 4) { await DisplayAlertAsync("Falta informação", "Escreve o título e um código com pelo menos 4 letras.", "OK"); return; }
                        PlataformaService.CriarPromocao(new Promocao(cod, titulo.Text.Trim(), (int)perc.Value, alvos[Math.Max(0, alvo.SelectedIndex)], validade.Date ?? DateTime.Today, descricao.Text?.Trim() ?? ""));
                        await DisplayAlertAsync("Criada", $"A promoção {cod} já aparece no plano de quem a pode usar.", "OK");
                        Construir();
                    })
                }
            }));

            foreach (var p in PlataformaService.Promocoes.OrderByDescending(p => p.Validade))
            {
                var cod = p.Codigo;
                var usada = PlataformaService.PromocaoAplicada?.Codigo == p.Codigo;
                c.Add(Ui.Cartao(new VerticalStackLayout
                {
                    Spacing = 6,
                    Children =
                    {
                        Ui.Linha(Ui.Subtitulo($"{p.Codigo} · −{p.Percentagem}%"), Ui.Chip(!p.Valida ? "Expirada" : p.Geral ? "Geral" : "Individual", p.Valida ? null : Ui.Vermelho.WithAlpha(0.25f))),
                        Ui.Texto(p.Titulo, 15),
                        Ui.Discreto($"{p.Alvo} · até {p.Validade:dd/MM/yyyy}" + (usada ? " · em uso pela Escola de Exemplo" : "")),
                        Ui.Botao("Apagar", async () =>
                        {
                            if (!await DisplayAlertAsync("Apagar promoção", $"Apagar {cod}?", "Apagar", "Cancelar")) return;
                            PlataformaService.ApagarPromocao(cod);
                            Construir();
                        }, contorno: true)
                    }
                }));
            }
        }

        private void Opinioes(VerticalStackLayout c)
        {
            var todas = PlataformaService.AvaliacoesPlataforma;
            var media = todas.Average(a => a.Estrelas);
            var resumo = new VerticalStackLayout { Spacing = 8, Children = { Ui.Linha(Ui.Subtitulo($"★ {media.ToString("0.0", EscolaService.Pt)} de 5"), Ui.Chip($"{todas.Count} opiniões")) } };
            for (var e = 5; e >= 1; e--)
            {
                var qtd = todas.Count(a => a.Estrelas == e);
                var barra = new ProgressBar { Progress = 0, ProgressColor = Color.FromArgb("#FFB300"), VerticalOptions = LayoutOptions.Center };
                var linha = new Grid { ColumnDefinitions = { new(new GridLength(40)), new(GridLength.Star), new(new GridLength(24)) }, ColumnSpacing = 8 };
                linha.Add(Ui.Texto($"{e}★", 14), 0);
                linha.Add(barra, 1);
                linha.Add(Ui.Texto(qtd.ToString(), 14), 2);
                resumo.Add(linha);
                _ = barra.ProgressTo((double)qtd / todas.Count, 600, Easing.CubicOut);
            }
            c.Add(Ui.Cartao(resumo));

            foreach (var a in todas)
                c.Add(Ui.Cartao(new VerticalStackLayout
                {
                    Spacing = 4,
                    Children =
                    {
                        Ui.Linha(Ui.Texto(a.Cliente, 15), new Label { Text = new string('★', a.Estrelas) + new string('☆', 5 - a.Estrelas), TextColor = Color.FromArgb("#FFB300") }),
                        Ui.Texto(a.Comentario.Length > 0 ? $"“{a.Comentario}”" : "Sem comentário.", 14),
                        Ui.Discreto(a.Quando.ToString("d 'de' MMMM", EscolaService.Pt))
                    }
                }));
        }

        private void Logs(VerticalStackLayout c)
        {
            var todos = LogService.Todos;
            c.Add(Ui.Cartao(new VerticalStackLayout
            {
                Spacing = 4,
                Children =
                {
                    Ui.Subtitulo("Dispositivo"),
                    Ui.Texto(LogService.Dispositivo, 14),
                    Ui.Discreto($"{todos.Count} registos · {todos.Count(l => l.Nivel == "ERRO")} erros · {todos.Count(l => l.Nivel == "AVISO")} avisos")
                }
            }));

            var filtros = new HorizontalStackLayout { Spacing = 8 };
            foreach (var f in new[] { "Todos", "ERRO", "AVISO", "INFO" })
            {
                var b = new Button { Text = f, FontSize = 12, Padding = new Thickness(12, 4), StyleClass = new[] { f == _nivelLog ? "SegmentoAtivo" : "SegmentoInativo" } };
                b.Clicked += (_, _) => { _nivelLog = f; Construir(); };
                filtros.Add(b);
            }
            c.Add(filtros);

            var lista = new VerticalStackLayout { Spacing = 0 };
            foreach (var l in todos.Where(l => _nivelLog == "Todos" || l.Nivel == _nivelLog).Take(120))
            {
                var cor = l.Nivel switch { "ERRO" => Ui.Vermelho, "AVISO" => Color.FromArgb("#FFA000"), _ => Ui.Cor("Gray500", "Gray300") };
                lista.Add(new VerticalStackLayout
                {
                    Spacing = 1,
                    Padding = new Thickness(0, 6),
                    Children =
                    {
                        new Label { Text = $"{l.Quando:dd/MM HH:mm:ss}  {l.Nivel}  {l.Origem}", FontSize = 11, FontFamily = "monospace", TextColor = cor },
                        new Label { Text = l.Mensagem, FontSize = 13, FontFamily = "monospace" }
                    }
                });
            }
            if (lista.Children.Count == 0) lista.Add(Ui.Discreto("Sem registos neste filtro."));
            c.Add(Ui.Cartao(lista));
            c.Add(Ui.Botao("Limpar registos", async () =>
            {
                if (!await DisplayAlertAsync("Limpar registos", "Apagar todos os registos técnicos deste dispositivo?", "Limpar", "Cancelar")) return;
                LogService.Limpar();
                LogService.Info("Suporte", "Registos limpos pelo suporte");
                Construir();
            }, contorno: true));
        }
    }
}
