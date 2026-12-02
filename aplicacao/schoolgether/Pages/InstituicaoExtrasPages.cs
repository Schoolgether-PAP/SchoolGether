using schoolgether.Controls;
using schoolgether.Services;

namespace schoolgether.Pages
{
    /// <summary>Instituição: partilha gratuita de materiais com outras escolas (importar e partilhar).</summary>
    public class RedePartilhaPage : ContentPage
    {
        private readonly VerticalStackLayout _raiz = new();
        private string _separador = "Explorar";

        public RedePartilhaPage() => Ui.Pagina("Rede de partilha", _raiz, this);

        protected override void OnAppearing()
        {
            base.OnAppearing();
            Construir();
        }

        private void Construir()
        {
            _raiz.Clear();
            _raiz.Add(Ui.Titulo("Rede de partilha"));
            _raiz.Add(Ui.Discreto("Materiais partilhados gratuitamente entre escolas SchoolGether. Ao importar, o material entra como rascunho para o professor rever antes de publicar."));

            var seg = new Grid { ColumnDefinitions = { new(GridLength.Star), new(GridLength.Star) }, ColumnSpacing = 8 };
            foreach (var (nome, col) in new[] { ("Explorar", 0), ("Os nossos", 1) })
            {
                var b = new Button { Text = nome, FontSize = 14, StyleClass = new[] { nome == _separador ? "SegmentoAtivo" : "SegmentoInativo" } };
                b.Clicked += (_, _) => { _separador = nome; Construir(); };
                seg.Add(b, col);
            }
            _raiz.Add(seg);

            var lista = new VerticalStackLayout { Spacing = 12 };
            if (_separador == "Explorar")
            {
                var importados = PlataformaService.Importados;
                foreach (var m in PlataformaService.Rede)
                {
                    var ja = importados.Contains(m.Id);
                    var mat = m;
                    lista.Add(Ui.Cartao(new VerticalStackLayout
                    {
                        Spacing = 8,
                        Children =
                        {
                            Ui.Linha(Ui.Discreto($"{m.Disciplina} · {m.Instituicao}"), Ui.Chip("Grátis")),
                            Ui.Subtitulo(m.Titulo),
                            Ui.Texto(m.Descricao, 14),
                            Ui.Discreto($"Por {m.Autor} · importado {m.Importacoes + (ja ? 1 : 0)} vezes"),
                            ja ? Ui.Chip("✓ Já está nos vossos materiais (rascunho)").Also(c => c.HorizontalOptions = LayoutOptions.Start)
                               : Ui.Botao("⬇️ Importar gratuitamente", async () =>
                               {
                                   if (!await DisplayAlertAsync("Importar", $"Importar \"{mat.Titulo}\" de {mat.Instituicao}? Fica como rascunho e o autor é sempre referido.", "Importar", "Cancelar")) return;
                                   PlataformaService.Importar(mat);
                                   Construir();
                               })
                        }
                    }));
                }
            }
            else
            {
                var partilhados = PlataformaService.PartilhadosNaRede;
                lista.Add(Ui.Discreto("Escolhe que materiais publicados as outras escolas podem ver e importar."));
                foreach (var m in EscolaService.Materiais.Where(m => m.Publicado))
                {
                    var id = m.Id;
                    var interruptor = new Switch { IsToggled = partilhados.Contains(m.Id), OnColor = Ui.Verde, VerticalOptions = LayoutOptions.Center };
                    interruptor.Toggled += (_, _) => PlataformaService.AlternarPartilha(id);
                    lista.Add(Ui.Cartao(Ui.Linha(new VerticalStackLayout { Children = { Ui.Texto(m.Titulo, 15), Ui.Discreto($"{m.Disciplina} · {m.Autor}") } }, interruptor)));
                }
            }
            _raiz.Add(lista);
            _ = Animacoes.EntrarAsync(lista);
        }
    }

    /// <summary>Instituição: plano, mudança de plano, promoções e faturas (fictícias).</summary>
    public class PlanoPage : ContentPage
    {
        private readonly VerticalStackLayout _raiz = new();

        public PlanoPage() => Ui.Pagina("Plano e faturação", _raiz, this);

        protected override void OnAppearing()
        {
            base.OnAppearing();
            Construir();
            _ = Animacoes.EntrarAsync(_raiz);
        }

        private void Construir()
        {
            _raiz.Clear();
            var atual = PlataformaService.PlanoAtual;
            var promo = PlataformaService.PromocaoAplicada;
            var usadas = InstituicaoService.ContasUsadas;

            _raiz.Add(Ui.Titulo("Plano e faturação"));
            _raiz.Add(Ui.Chip("Demonstração · valores fictícios, sem pagamentos reais").Also(c => c.HorizontalOptions = LayoutOptions.Start));

            var barra = new ProgressBar { Progress = 0, ProgressColor = Ui.Verde };
            _raiz.Add(Ui.Cartao(new VerticalStackLayout
            {
                Spacing = 8,
                Children =
                {
                    Ui.Linha(Ui.Subtitulo($"Plano {atual.Nome}"), new Label { Text = $"{atual.PrecoMensal:0} €/mês", FontSize = 20, FontFamily = "OpenSansSemibold" }),
                    barra,
                    Ui.Discreto($"{usadas} de {atual.Contas} contas usadas"),
                    promo is null ? Ui.Discreto("Sem promoção aplicada.") : Ui.Texto($"🏷️ {promo.Titulo}: −{promo.Percentagem}% na próxima fatura ({promo.Codigo})", 14)
                }
            }));
            _ = barra.ProgressTo(Math.Min(1, (double)usadas / atual.Contas), 700, Easing.CubicOut);

            // ofertas
            var ofertas = PlataformaService.PromocoesPara(EscolaService.Instituicao);
            if (ofertas.Count > 0)
            {
                var caixa = new VerticalStackLayout { Spacing = 10, Children = { Ui.Subtitulo("🎁 Ofertas para vocês") } };
                foreach (var o in ofertas)
                {
                    var aplicada = promo?.Codigo == o.Codigo;
                    var codigo = o.Codigo;
                    caixa.Add(new VerticalStackLayout
                    {
                        Spacing = 6,
                        Children =
                        {
                            Ui.Linha(Ui.Texto($"{o.Titulo} · −{o.Percentagem}%", 16), Ui.Chip(o.Geral ? "Geral" : "Só para vocês", o.Geral ? null : Color.FromArgb("#E91E63").WithAlpha(0.25f))),
                            Ui.Discreto($"{o.Descricao} Válida até {o.Validade:dd/MM/yyyy}."),
                            Ui.Botao(aplicada ? "Retirar oferta" : $"Aplicar {o.Codigo}", () => { PlataformaService.AplicarPromocao(aplicada ? null : codigo); Construir(); return Task.CompletedTask; }, contorno: aplicada)
                        }
                    });
                }
                _raiz.Add(Ui.Cartao(caixa));
            }

            // planos
            _raiz.Add(Ui.Subtitulo("Mudar de plano"));
            foreach (var p in PlataformaService.Planos)
            {
                var plano = p;
                var desconto = promo is null ? 0 : p.PrecoMensal * promo.Percentagem / 100m;
                var conteudo = new VerticalStackLayout
                {
                    Spacing = 6,
                    Children =
                    {
                        Ui.Linha(Ui.Subtitulo(p.Nome), new Label { Text = desconto > 0 ? $"{p.PrecoMensal - desconto:0.##} € (era {p.PrecoMensal:0} €)" : $"{p.PrecoMensal:0} €/mês", FontFamily = "OpenSansSemibold" })
                    }
                };
                foreach (var i in p.Inclui) conteudo.Add(Ui.Texto($"✓ {i}", 14));
                if (p.Nome == atual.Nome) conteudo.Add(Ui.Chip("Plano atual").Also(c => c.HorizontalOptions = LayoutOptions.Start));
                else conteudo.Add(Ui.Botao(p.PrecoMensal > atual.PrecoMensal ? "⬆️ Subir para este plano" : "⬇️ Descer para este plano", async () =>
                {
                    if (plano.Contas < usadas)
                    {
                        await DisplayAlertAsync("Não é possível", $"Têm {usadas} contas e o plano {plano.Nome} só permite {plano.Contas}.", "OK");
                        return;
                    }
                    if (!await DisplayAlertAsync("Mudar de plano", $"Passar do {atual.Nome} para o {plano.Nome}?\nNovo valor: {plano.PrecoMensal - desconto:0.##} €/mês (fictício).", "Confirmar", "Cancelar")) return;
                    PlataformaService.MudarPlano(plano);
                    await DisplayAlertAsync("Plano alterado", $"Agora estão no plano {plano.Nome}. A fatura (fictícia) já aparece em baixo.", "OK");
                    Construir();
                }, contorno: true));
                _raiz.Add(Ui.Cartao(conteudo));
            }

            // faturas
            var faturas = PlataformaService.Faturas;
            var lista = new VerticalStackLayout { Spacing = 10, Children = { Ui.Linha(Ui.Subtitulo("Faturas"), Ui.Chip($"{faturas.Sum(f => f.Total):0.##} € no total")) } };
            foreach (var f in faturas)
                lista.Add(Ui.Linha(
                    new VerticalStackLayout { Children = { Ui.Texto(f.Descricao, 14), Ui.Discreto($"{f.Numero} · {f.Data:dd/MM/yyyy}" + (f.Desconto > 0 ? $" · desconto {f.Desconto:0.##} €" : "")) } },
                    new Label { Text = $"{f.Total:0.00} €", FontFamily = "OpenSansSemibold", VerticalOptions = LayoutOptions.Center }));
            _raiz.Add(Ui.Cartao(lista));
        }
    }

    /// <summary>Instituição: sanções individuais a alunos e professores (advertência, suspensão, restrição).</summary>
    public class SancoesPage : ContentPage
    {
        private readonly VerticalStackLayout _raiz = new();
        private static readonly string[] Tipos = { "Advertência", "Suspensão (3 dias)", "Suspensão (7 dias)", "Suspensão (até levantar)", "Sem publicar materiais (7 dias)" };

        public SancoesPage() => Ui.Pagina("Sanções", _raiz, this);

        protected override void OnAppearing()
        {
            base.OnAppearing();
            Construir();
        }

        private void Construir()
        {
            _raiz.Clear();
            _raiz.Add(Ui.Titulo("Sanções"));
            _raiz.Add(Ui.Discreto("Aplicadas a uma pessoa de cada vez, sempre com motivo. A pessoa suspensa não consegue entrar na app até a suspensão terminar ou ser levantada."));

            var pessoas = new List<(string Nome, string Papel)> { (AuthService.Aluno.Nome, "Aluno"), (AuthService.Docente.Nome, "Professor") };
            pessoas.AddRange(InstituicaoService.Professores.Select(p => (p.Nome, "Professor")));
            pessoas.AddRange(InstituicaoService.Alunos.Select(a => (a.Nome, "Aluno")));
            pessoas = pessoas.DistinctBy(p => p.Nome).ToList();

            var quem = new Picker { Title = "Pessoa", ItemsSource = pessoas.Select(p => $"{p.Nome} ({p.Papel})").ToList(), SelectedIndex = 0 };
            var tipo = new Picker { Title = "Sanção", ItemsSource = Tipos, SelectedIndex = 0 };
            var motivo = new Editor { Placeholder = "Motivo (obrigatório, a pessoa vai vê-lo)", AutoSize = EditorAutoSizeOption.TextChanges, MinimumHeightRequest = 70, MaxLength = 200 };

            _raiz.Add(Ui.Cartao(new VerticalStackLayout
            {
                Spacing = 8,
                Children =
                {
                    Ui.Subtitulo("Nova sanção"),
                    Ui.Rotulo("Pessoa"), Ui.Campo(quem),
                    Ui.Rotulo("Tipo"), Ui.Campo(tipo),
                    Ui.Rotulo("Motivo"), Ui.Campo(motivo),
                    Ui.Botao("Aplicar sanção", async () =>
                    {
                        if (string.IsNullOrWhiteSpace(motivo.Text)) { await DisplayAlertAsync("Falta o motivo", "Escreve o motivo da sanção.", "OK"); return; }
                        var p = pessoas[Math.Max(0, quem.SelectedIndex)];
                        var t = Tipos[Math.Max(0, tipo.SelectedIndex)];
                        int? dias = t.Contains("3 dias") ? 3 : t.Contains("7 dias") ? 7 : t == "Advertência" ? 30 : null;
                        if (!await DisplayAlertAsync("Confirmar sanção", $"{t} para {p.Nome}.\nMotivo: {motivo.Text.Trim()}", "Aplicar", "Cancelar")) return;
                        PlataformaService.AplicarSancao(p.Nome, p.Papel, t, motivo.Text.Trim(), dias, SessionService.Current?.Nome ?? EscolaService.Instituicao);
                        Construir();
                    })
                }
            }));

            var todas = PlataformaService.Sancoes;
            var lista = new VerticalStackLayout { Spacing = 0, Children = { Ui.Linha(Ui.Subtitulo("Histórico"), Ui.Chip($"{todas.Count(s => s.Ativa)} ativas")) } };
            if (todas.Count == 0) lista.Add(Ui.Discreto("Sem sanções. 👍"));
            foreach (var s in todas)
            {
                var id = s.Id;
                var estado = s.Ativa ? Ui.Chip("Ativa", Ui.Vermelho.WithAlpha(0.25f)) : Ui.Chip(s.Levantada ? "Levantada" : "Terminou");
                var info = new VerticalStackLayout
                {
                    Spacing = 2,
                    Padding = new Thickness(0, 10),
                    Children =
                    {
                        Ui.Linha(Ui.Texto($"{s.Pessoa} · {s.Papel}", 15), estado),
                        Ui.Texto(s.Tipo, 14),
                        Ui.Discreto($"“{s.Motivo}” · {s.Inicio:dd/MM}" + (s.Fim is { } f ? $" → {f:dd/MM}" : " → até levantar") + $" · por {s.AplicadaPor}")
                    }
                };
                if (s.Ativa)
                    info.Add(Ui.Botao("Levantar sanção", async () =>
                    {
                        if (!await DisplayAlertAsync("Levantar sanção", $"Terminar já a sanção de {s.Pessoa}?", "Levantar", "Cancelar")) return;
                        PlataformaService.LevantarSancao(id);
                        Construir();
                    }, contorno: true));
                lista.Add(info);
            }
            _raiz.Add(Ui.Cartao(lista));
        }
    }

    /// <summary>Instituição: avaliar a plataforma e controlar o acesso assistido do suporte.</summary>
    public class SuporteOpiniaoPage : ContentPage
    {
        private readonly VerticalStackLayout _raiz = new();

        public SuporteOpiniaoPage() => Ui.Pagina("Suporte e opinião", _raiz, this);

        protected override void OnAppearing()
        {
            base.OnAppearing();
            Construir();
            _ = Animacoes.EntrarAsync(_raiz);
        }

        private void Construir()
        {
            _raiz.Clear();
            _raiz.Add(Ui.Titulo("Suporte e opinião"));

            // acesso assistido
            var ate = PlataformaService.AcessoSuporteAte;
            var acesso = new VerticalStackLayout
            {
                Spacing = 8,
                Children =
                {
                    Ui.Linha(Ui.Subtitulo("🛟 Acesso assistido"), Ui.Chip(ate is null ? "Desligado" : $"Ligado até {ate:dd/MM HH:mm}", ate is null ? null : Ui.Verde.WithAlpha(0.3f))),
                    Ui.Texto("Se precisarem de ajuda, podem deixar a equipa de suporte entrar no vosso painel por tempo limitado. Fica tudo registado e podem desligar a qualquer momento.", 14)
                }
            };
            if (ate is null)
            {
                var horas = new Picker { ItemsSource = new[] { "1 hora", "24 horas", "3 dias" }, SelectedIndex = 1 };
                acesso.Add(Ui.Campo(horas));
                acesso.Add(Ui.Botao("Autorizar acesso do suporte", async () =>
                {
                    var h = horas.SelectedIndex switch { 0 => 1, 2 => 72, _ => 24 };
                    if (!await DisplayAlertAsync("Autorizar acesso", $"O suporte vai poder ver e mexer no painel da escola durante {horas.SelectedItem}. Continuar?", "Autorizar", "Cancelar")) return;
                    PlataformaService.PermitirAcesso(h);
                    Construir();
                }));
            }
            else
                acesso.Add(Ui.Botao("Retirar acesso agora", () => { PlataformaService.RevogarAcesso(); Construir(); return Task.CompletedTask; }, contorno: true));

            var hist = PlataformaService.HistoricoAcessos;
            if (hist.Count > 0)
            {
                acesso.Add(Ui.Rotulo("Registo de acessos"));
                foreach (var h in hist.Take(6)) acesso.Add(Ui.Discreto(h));
            }
            _raiz.Add(Ui.Cartao(acesso));

            // avaliar a plataforma
            var minha = PlataformaService.MinhaAvaliacaoPlataforma;
            var escolha = minha?.Estrelas ?? 0;
            var estrelas = new HorizontalStackLayout { Spacing = 8 };
            void Pintar() { for (var i = 0; i < 5; i++) ((Label)estrelas.Children[i]).Text = i < escolha ? "★" : "☆"; }
            for (var i = 0; i < 5; i++)
            {
                var n = i + 1;
                var e = new Label { FontSize = 38, TextColor = Color.FromArgb("#FFB300") };
                e.GestureRecognizers.Add(new TapGestureRecognizer { Command = new Command(async () => { escolha = n; Pintar(); await e.ScaleToAsync(1.3, 90); await e.ScaleToAsync(1, 120); }) });
                estrelas.Add(e);
            }
            Pintar();
            var comentario = new Editor { Placeholder = "O que está a correr bem? O que podemos melhorar?", Text = minha?.Comentario, AutoSize = EditorAutoSizeOption.TextChanges, MinimumHeightRequest = 80, MaxLength = 300 };
            _raiz.Add(Ui.Cartao(new VerticalStackLayout
            {
                Spacing = 10,
                Children =
                {
                    Ui.Subtitulo("⭐ Avaliar a SchoolGether"),
                    Ui.Discreto(minha is null ? "A vossa opinião vai diretamente para a equipa." : $"Avaliaram a {minha.Quando:dd/MM}. Podem atualizar."),
                    estrelas,
                    Ui.Campo(comentario),
                    Ui.Botao(minha is null ? "Enviar avaliação" : "Atualizar avaliação", async () =>
                    {
                        if (escolha == 0) { await DisplayAlertAsync("Escolham as estrelas", "Toquem de 1 a 5 estrelas.", "OK"); return; }
                        PlataformaService.AvaliarPlataforma(escolha, comentario.Text?.Trim() ?? string.Empty);
                        await DisplayAlertAsync("Obrigado!", "A avaliação foi enviada à equipa SchoolGether.", "OK");
                        Construir();
                    })
                }
            }));
        }
    }
}
