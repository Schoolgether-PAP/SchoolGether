using schoolgether.Services;

namespace schoolgether.Pages
{
    [QueryProperty(nameof(MaterialId), "id")]
    public partial class MaterialDetalhePage : ContentPage
    {
        public MaterialDetalhePage()
        {
            InitializeComponent();
        }

        public string MaterialId { get; set; } = string.Empty;

        private int Numero => int.TryParse(MaterialId, out var id) ? id : 0;

        protected override void OnAppearing()
        {
            base.OnAppearing();
            Mostrar();
            _ = Animacoes.EntrarAsync(Raiz);
        }

        private void Mostrar()
        {
            var m = EscolaService.Material(Numero);
            if (m is null)
                return;

            var docente = SessionService.Current?.Role == "docente";
            CabecalhoLabel.Text = $"{EscolaService.Turma(m.TurmaId)?.Nome} · {m.Disciplina}";
            TituloLabel.Text = m.Titulo;
            DescricaoLabel.Text = m.Descricao.Length > 0 ? m.Descricao : "Sem descrição.";
            AutorLabel.Text = $"Partilhado por {EscolaService.Mostrar(m.Autor)}";
            DataLabel.Text = $"{m.CriadoEm.ToString("d 'de' MMMM 'de' yyyy", EscolaService.Pt)} · ano letivo {m.AnoLetivo}";
            LigacaoBtn.IsVisible = !string.IsNullOrEmpty(m.Ligacao);

            EstadoChip.IsVisible = docente;
            EstadoLabel.Text = m.Publicado ? "Publicado" : "Rascunho";
            EstadoBtn.IsVisible = docente;
            EstadoBtn.Text = m.Publicado ? "Passar a rascunho" : "Publicar";
            ApagarBtn.IsVisible = docente;

            if (SessionService.Current?.Role == "aluno")
                MostrarExtrasAluno(m);
        }

        private View? _extras;

        /// <summary>Leitura offline protegida e avaliação do material (só para alunos).</summary>
        private void MostrarExtrasAluno(Models.MaterialEscolar m)
        {
            if (_extras is not null) Raiz.Remove(_extras);
            var caixa = new VerticalStackLayout { Spacing = 14 };

            var offline = OfflineService.TemCopia(m.Id);
            caixa.Add(Controls.Ui.Botao(offline ? "📖 Ler offline (guardado)" : "⬇️ Guardar para ler offline", async () =>
            {
                if (!OfflineService.TemCopia(m.Id))
                {
                    await OfflineService.GuardarAsync(m);
                    await DisplayAlertAsync("Guardado", $"Podes ler \"{m.Titulo}\" sem internet durante {OfflineService.DiasValidade} dias. Fica cifrado e só abre na app.", "OK");
                }
                await Shell.Current.GoToAsync($"Leitor?id={m.Id}");
            }, contorno: true));

            var avaliacoes = ConquistasService.AvaliacoesDoMaterial(m.Id);
            var minha = ConquistasService.MinhaAvaliacao(m.Id);
            var media = avaliacoes.Count == 0 ? 0 : avaliacoes.Average(a => a.Estrelas);
            var cartao = new VerticalStackLayout { Spacing = 10 };
            cartao.Add(Controls.Ui.Linha(Controls.Ui.Subtitulo("Avaliação dos alunos"), Controls.Ui.Chip(avaliacoes.Count == 0 ? "sem avaliações" : $"★ {media.ToString("0.0", EscolaService.Pt)} · {avaliacoes.Count}")));

            // estrelas para tocar
            var escolha = minha?.Estrelas ?? 0;
            var estrelas = new HorizontalStackLayout { Spacing = 6 };
            var comentario = new Entry { Placeholder = "Comentário (opcional): o que ajudou ou faltou?", Text = minha?.Comentario, MaxLength = 140 };
            void Pintar() { for (var i = 0; i < 5; i++) ((Label)estrelas.Children[i]).Text = i < escolha ? "★" : "☆"; }
            for (var i = 0; i < 5; i++)
            {
                var n = i + 1;
                var estrela = new Label { FontSize = 34, TextColor = Color.FromArgb("#FFB300") };
                estrela.GestureRecognizers.Add(new TapGestureRecognizer { Command = new Command(async () => { escolha = n; Pintar(); await estrela.ScaleToAsync(1.3, 90); await estrela.ScaleToAsync(1, 120); }) });
                estrelas.Add(estrela);
            }
            Pintar();
            cartao.Add(estrelas);
            cartao.Add(Controls.Ui.Campo(comentario));
            cartao.Add(Controls.Ui.Botao(minha is null ? "Enviar avaliação" : "Atualizar avaliação", async () =>
            {
                if (escolha == 0) { await DisplayAlertAsync("Escolhe as estrelas", "Toca de 1 a 5 estrelas.", "OK"); return; }
                ConquistasService.Avaliar(m.Id, escolha, comentario.Text?.Trim() ?? string.Empty);
                await DisplayAlertAsync("Obrigado!", "A tua avaliação ajuda o professor a melhorar os materiais. +15 pontos", "OK");
                MostrarExtrasAluno(m);
            }));

            foreach (var a in avaliacoes.Take(4))
                cartao.Add(new VerticalStackLayout { Spacing = 2, Children = { Controls.Ui.Linha(Controls.Ui.Texto(a.Aluno, 14), new Label { Text = new string('★', a.Estrelas), TextColor = Color.FromArgb("#FFB300") }), Controls.Ui.Discreto(a.Comentario.Length > 0 ? a.Comentario : "Sem comentário.") } });

            caixa.Add(Controls.Ui.Cartao(cartao));
            _extras = caixa;
            Raiz.Add(caixa);
        }

        private async void OnLigacaoClicked(object? sender, EventArgs e)
        {
            if (EscolaService.Material(Numero)?.Ligacao is { } ligacao && Uri.TryCreate(ligacao, UriKind.Absolute, out var uri) && uri.Scheme is "http" or "https")
                await Launcher.Default.OpenAsync(uri);
        }

        private void OnEstadoClicked(object? sender, EventArgs e)
        {
            EscolaService.AlternarPublicado(Numero);
            Mostrar();
        }

        private async void OnApagarClicked(object? sender, EventArgs e)
        {
            var m = EscolaService.Material(Numero);
            if (m is null)
                return;

            if (await DisplayAlertAsync("Apagar material", $"Apagar \"{m.Titulo}\"? Esta ação não pode ser desfeita.", "Apagar", "Cancelar"))
            {
                EscolaService.Apagar(Numero);
                await Shell.Current.GoToAsync("..");
            }
        }
    }
}
