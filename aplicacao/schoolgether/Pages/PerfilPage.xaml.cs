using schoolgether.Services;

namespace schoolgether.Pages
{
    public partial class PerfilPage : ContentPage
    {
        public PerfilPage()
        {
            InitializeComponent();
        }

        protected override void OnAppearing()
        {
            base.OnAppearing();
            Mostrar();
            _ = Animacoes.EntrarAsync(Raiz);
        }

        private static bool Escuro => Application.Current?.RequestedTheme == AppTheme.Dark;

        private void Mostrar()
        {
            Header.Atualizar();
            var conta = SessionService.Current;
            if (conta is null)
                return;

            NomeLabel.Text = conta.Nome;
            PerfilLabel.Text = conta.Rotulo;
            EmailLabel.Text = conta.Email;
            InstituicaoLabel.Text = conta.Role == "suporte" ? "SaguiLearn" : EscolaService.Instituicao;
            LigacaoLabel.Text = ApiService.Ligado ? "🟢 Conta da base de dados (online)" : "🧪 Conta de demonstração (neste dispositivo)";
            var dias = ConquistasService.SequenciaAtual;
            AtividadeLabel.Text = $"{dias} {(dias == 1 ? "dia seguido" : "dias seguidos")} · recorde {ConquistasService.MelhorSequencia}";

            InicialGrande.Text = conta.Inicial;
            var foto = PerfilService.FotoSource;
            FotoGrande.Source = foto;
            FotoGrande.IsVisible = foto is not null;

            var estado = PerfilService.EstadoAtual;
            EstadoLabel.Text = $"{estado.Emoji} {estado.Nome}  ▾";
            var msg = PerfilService.Mensagem;
            MensagemLabel.Text = msg.Length > 0 ? $"“{msg}”" : "✏️ Toca para escrever uma mensagem";
            MensagemLabel.Opacity = msg.Length > 0 ? 1 : 0.6;

            var turmas = EscolaService.TurmasDe(conta).Count();
            var materiais = conta.Role == "docente"
                ? EscolaService.Materiais.Count(m => m.Autor == EscolaService.NomeDocente)
                : EscolaService.Materiais.Count(m => m.Publicado && m.TurmaId == "A");
            var media = EscolaService.Media(EscolaService.Notas.Select(n => n.Valor));
            ResumoLabel.Text = conta.Role == "instituicao"
                ? $"{InstituicaoService.Professores.Count} professores · {InstituicaoService.TotalAlunos} alunos · {EscolaService.Turmas.Length} turmas"
                : conta.Role == "docente"
                ? $"{turmas} turmas · {materiais} materiais · {ManuaisService.Criados.Count} manuais"
                : $"{turmas} turma · {materiais} materiais · média {(media is { } v ? EscolaService.Formatar(v) : "–")}";

            ResumoCard.IsVisible = conta.Role != "suporte";
            MelhorarLabel.IsVisible = conta.Role is "aluno" or "docente";
            MelhorarLabel.Text = conta.Role == "docente" ? "📊 Toca para ver as tuas turmas, alunos em risco e o que falta corrigir ›" : "🎯 Toca para ver onde podes melhorar ›";
            TemaBtn.Text = Escuro ? "Usar modo claro" : "Usar modo escuro";
            TrocarBtn.Text = conta.Role == "docente" ? "Ver área do aluno" : "Ver área do docente";
            TrocarBtn.IsVisible = conta.Role is "aluno" or "docente" && !ApiService.Ligado;
        }

        private async void OnFotoTapped(object? sender, TappedEventArgs e)
        {
            if (sender is VisualElement toque) await Animacoes.ToqueAsync(toque);
            const string camara = "📷 Tirar foto", galeria = "🖼️ Escolher da galeria", remover = "🗑️ Remover foto";
            var opcoes = new List<string>();
            if (MediaPicker.Default.IsCaptureSupported) opcoes.Add(camara);
            opcoes.Add(galeria);
            if (PerfilService.Foto is not null) opcoes.Add(remover);

            var escolha = await DisplayActionSheetAsync("Foto de perfil", "Cancelar", null, opcoes.ToArray());
            try
            {
                if (escolha == remover)
                    PerfilService.RemoverFoto();
                else if (escolha is camara or galeria)
                {
                    var ficheiros = escolha == camara
                        ? new List<FileResult?> { await MediaPicker.Default.CapturePhotoAsync() }
                        : (await MediaPicker.Default.PickPhotosAsync(new MediaPickerOptions { SelectionLimit = 1 }))?.Cast<FileResult?>().ToList();
                    if (ficheiros?.FirstOrDefault() is { } ficheiro)
                        await PerfilService.GuardarFotoAsync(ficheiro);
                }
            }
            catch (PermissionException)
            {
                await DisplayAlertAsync("Sem permissão", "Dá permissão à SchoolGether nas definições do telemóvel para usar a câmara.", "OK");
            }
            catch (Exception ex)
            {
                LogService.Aviso("Perfil", $"Não foi possível mudar a foto: {ex.GetType().Name}");
                await DisplayAlertAsync("Ups", "Não foi possível mudar a foto. Tenta outra vez.", "OK");
            }
            Mostrar();
        }

        private async void OnEstadoTapped(object? sender, TappedEventArgs e)
        {
            if (sender is VisualElement toque) await Animacoes.ToqueAsync(toque);
            var nomes = PerfilService.Estados.Select(s => $"{s.Emoji} {s.Nome}").ToArray();
            var escolha = await DisplayActionSheetAsync("O teu estado", "Cancelar", null, nomes);
            var i = Array.IndexOf(nomes, escolha);
            if (i < 0) return;
            PerfilService.DefinirEstado(PerfilService.Estados[i].Id);
            Mostrar();
        }

        private async void OnMensagemTapped(object? sender, TappedEventArgs e)
        {
            var texto = await DisplayPromptAsync("Mensagem do perfil", "Uma frase curta sobre ti (ex.: «A preparar o exame de Matemática 💪»).",
                "Guardar", "Cancelar", maxLength: 80, initialValue: PerfilService.Mensagem);
            if (texto is null) return;
            PerfilService.DefinirMensagem(texto);
            Mostrar();
        }

        private async void OnCopiarClicked(object? sender, EventArgs e)
        {
            if (SessionService.Current?.Email is not { } email) return;
            await Clipboard.Default.SetTextAsync(email);
            if (sender is Button b)
            {
                b.Text = "Copiado ✓";
                await Task.Delay(1500);
                b.Text = "Copiar";
            }
        }

        private async void OnResumoTapped(object? sender, TappedEventArgs e)
        {
            var role = SessionService.Current?.Role;
            if (role is not ("aluno" or "docente")) return;
            if (sender is VisualElement toque) await Animacoes.ToqueAsync(toque);
            await Shell.Current.GoToAsync(role == "docente" ? "DocenteResumo" : "Melhorar");
        }

        private void OnTemaClicked(object? sender, EventArgs e)
        {
            ThemeService.Apply(Escuro ? ThemeChoice.Claro : ThemeChoice.Escuro);
            Mostrar();
        }

        // Só demonstração: troca entre as duas contas de exemplo sem voltar ao login
        private void OnTrocarClicked(object? sender, EventArgs e)
        {
            SessionService.Set(SessionService.Current?.Role == "docente" ? AuthService.Aluno : AuthService.Docente);
            Mostrar();
        }

        private async void OnSairClicked(object? sender, EventArgs e)
        {
            SessionService.Clear();
            await Shell.Current.GoToAsync("//Login");
        }
    }
}
