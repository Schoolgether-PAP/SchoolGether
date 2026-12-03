using schoolgether.Models;
using schoolgether.Services;

namespace schoolgether.Pages
{
    public partial class TurmasPage : ContentPage
    {
        public TurmasPage()
        {
            InitializeComponent();
        }

        protected override void OnAppearing()
        {
            base.OnAppearing();
            Carregar();
            _ = Animacoes.EntrarAsync(Raiz);
        }

        private static bool _avisoSancaoMostrado;

        protected override async void OnNavigatedTo(NavigatedToEventArgs args)
        {
            base.OnNavigatedTo(args);
            // a pessoa sancionada vê sempre o motivo (uma vez por sessão)
            if (_avisoSancaoMostrado || PlataformaService.SancaoAtiva(SessionService.Current?.Nome ?? "") is not { } s) return;
            _avisoSancaoMostrado = true;
            await DisplayAlertAsync($"⚠️ {s.Tipo}", $"A escola registou: {s.Motivo}" + (s.Fim is { } f ? $"\nVálida até {f:dd/MM/yyyy}." : ""), "Percebi");
        }

        private void Carregar()
        {
            Header.Atualizar();
            var conta = SessionService.Current;
            if (conta is null)
                return;

            var docente = conta.Role == "docente";
            SubtituloLabel.Text = $"{conta.Rotulo} · ano letivo {EscolaService.AnoLetivoAtual}";

            var turmas = EscolaService.TurmasDe(conta).Select(t =>
            {
                var disciplinas = docente
                    ? t.Disciplinas.Where(d => d.Professor == EscolaService.NomeDocente)
                    : t.Disciplinas;
                var detalhe = docente ? $"{t.Ano} · {InstituicaoService.AlunosNaTurma(t.Id)} alunos" : $"{t.Ano} · {t.AnoLetivo}";
                var nomes = disciplinas.Select(d => d.Nome);
                if (!docente) nomes = nomes.Concat(TarefasService.Extras);
                return new TurmaItem(t.Id, t.Curso, t.Nome, detalhe, nomes.ToArray());
            }).ToList();

            BindableLayout.SetItemsSource(TurmasLista, turmas);

            TrabalhosCard.IsVisible = !docente;
            AvisosCard.IsVisible = !docente;
            AdicionarDisciplinaBotao.IsVisible = !docente;
            DocenteTrabalhosBotao.IsVisible = docente;
            if (docente)
                Resumo.ItemsSource = ResumoDocente();
            else
            {
                var entregues = EscolaService.Entregues;
                var pendentes = EscolaService.TrabalhosDoAluno.Where(t => !entregues.Contains(t.Id)).OrderBy(t => t.Entrega ?? DateTime.MaxValue).ToList();
                var total = EscolaService.TrabalhosDoAluno.Length;
                PendentesLabel.Text = pendentes.Count == 0 ? "Tudo em dia" : $"{pendentes.Count} por entregar";
                var proximo = pendentes.FirstOrDefault();
                ProximoTrabalhoLabel.Text = proximo?.Titulo ?? "Não tens trabalhos pendentes 🎉";
                ProximoPrazoLabel.Text = proximo is null ? $"{total} de {total} entregues" : $"{proximo.Disciplina} · {EscolaService.Prazo(proximo.Entrega).Texto}";
                _ = TrabalhosBarra.ProgressTo(total == 0 ? 0 : (double)(total - pendentes.Count) / total, 600, Easing.CubicOut);

                var aviso = EscolaService.AvisosDoAluno.OrderByDescending(a => a.Quando).FirstOrDefault();
                var ev = EscolaService.ProximoEvento();
                var notas = TarefasService.Submissoes.Select(TarefasService.Nota).ToList();
                Resumo.ItemsSource = new List<DisciplinaItem>
                {
                    new("🎯 Onde posso melhorar", "Vê as disciplinas a reforçar e o teu plano da semana", "Melhorar"),
                    new("📝 Trabalhos", proximo is null ? "Tudo entregue, parabéns!" : $"{pendentes.Count} por entregar · próximo: {proximo.Titulo}", "Trabalhos"),
                    new("📊 Notas dos trabalhos", notas.Count == 0 ? "Faz um trabalho na app para veres a correção" : $"Média {EscolaService.Formatar(notas.Average())} em {notas.Count} trabalho(s)", "Trabalhos"),
                    new("📅 Próximo evento", ev is null ? "Sem eventos marcados" : $"{ev.Titulo} · {ev.Inicio:dd/MM}", "//Calendario"),
                    new("📢 Último aviso", aviso?.Texto ?? "Sem avisos", string.Empty),
                    new("➕ Disciplinas opcionais", TarefasService.Extras.Count == 0 ? "Junta-te com o código do professor" : string.Join(", ", TarefasService.Extras), "AdicionarDisciplina"),
                };

                BindableLayout.SetItemsSource(AvisosLista, EscolaService.AvisosDoAluno
                    .OrderByDescending(a => a.Quando)
                    .Select(a => new DisciplinaItem(a.Texto, InstituicaoService.QuandoTexto(a.Quando), string.Empty))
                    .ToList());
            }

            var evento = EscolaService.ProximoEvento();
            EventoCard.IsVisible = evento is not null;
            if (evento is not null)
            {
                EventoTitulo.Text = evento.Titulo;
                EventoDetalhe.Text = $"{evento.Inicio:dd/MM} · {EscolaService.Horas(evento)} · {evento.Local}";
            }
        }

        /// <summary>Cartões do resumo deslizante do docente: o que precisa de fazer hoje.</summary>
        private static List<DisciplinaItem> ResumoDocente()
        {
            var trabalhos = ProfessorService.TrabalhosDoDocente();
            var porCorrigir = trabalhos.Select(t => (t, n: ProfessorService.Entregas(t).Count(e => e.Entregou && e.Nota is null))).Where(x => x.n > 0).ToList();
            var aFechar = trabalhos.Where(t => t.Entrega is { } d && d >= DateTime.Now).OrderBy(t => t.Entrega).FirstOrDefault();
            var conta = SessionService.Current!;
            var turmas = EscolaService.TurmasDe(conta).ToList();
            var risco = turmas.SelectMany(t => ProfessorService.ResumoDaTurma(t.Id)).Where(a => a.EmRisco).ToList();
            var pendentes = ProfessorService.Propostas.Count(p => p.Autor == EscolaService.NomeDocenteAtual && p.Estado == EstadoProposta.Pendente);
            var ev = EscolaService.ProximoEvento();

            return new List<DisciplinaItem>
            {
                new("✏️ Por corrigir", porCorrigir.Count == 0 ? "Está tudo corrigido 🎉" : $"{porCorrigir.Sum(x => x.n)} entregas em {porCorrigir.Count} trabalho(s) · a mais antiga: {porCorrigir[0].t.Titulo}", "ProfTrabalhos"),
                new("⏰ Próximo prazo", aFechar is null ? "Sem prazos marcados" : $"{aFechar.Titulo} · turma {aFechar.TurmaId} · {EscolaService.Prazo(aFechar.Entrega).Texto}", aFechar is null ? "CriarTrabalho" : $"ProfTrabalho?id={aFechar.Id}"),
                new("⚠️ Alunos em risco", risco.Count == 0 ? "Ninguém com média negativa ou trabalhos em falta" : $"{risco.Count}: {string.Join(", ", risco.Take(3).Select(a => a.Nome))}{(risco.Count > 3 ? "…" : "")}", "DocenteResumo"),
                new("📅 Próximo evento", (ev is null ? "Sem eventos marcados" : $"{ev.Titulo} · {ev.Inicio:dd/MM}") + (pendentes > 0 ? $" · {pendentes} proposta(s) à espera" : ""), "//Calendario"),
                new("📢 Avisos", $"{ProfessorService.AvisosPublicados.Count(a => a.Autor == EscolaService.NomeDocenteAtual)} publicados por ti · escreve um novo", "Avisos"),
                new("📖 Os meus manuais", ManuaisService.Criados.Count == 0 ? "Escreve um manual com páginas para os teus alunos" : $"{ManuaisService.Criados.Count} manual(ais) no catálogo", "MeusManuais"),
            };
        }

        private void OnRefreshing(object? sender, EventArgs e)
        {
            Carregar();
            Atualizar.IsRefreshing = false;
        }

        private static string? IdDe(object? sender) => (sender as BindableObject)?.BindingContext is TurmaItem t ? t.Id : null;

        // o docente abre a turma por dentro (alunos, notas, pauta); o aluno vê as suas notas
        private static string RotaTurma(string id) => SessionService.Current?.Role == "docente" ? $"TurmaDocente?id={id}" : $"TurmaDetalhe?id={id}";

        private async void OnTurmaTapped(object? sender, TappedEventArgs e)
        {
            if (sender is VisualElement toque) await Animacoes.ToqueAsync(toque);
            if (IdDe(sender) is { } id)
                await Shell.Current.GoToAsync(RotaTurma(id));
        }

        private async void OnDetalhesClicked(object? sender, EventArgs e)
        {
            if (IdDe(sender) is { } id)
                await Shell.Current.GoToAsync(RotaTurma(id));
        }

        private async void OnVerMateriaisClicked(object? sender, EventArgs e)
        {
            if (IdDe(sender) is { } id)
                await Shell.Current.GoToAsync($"//Materiais?turma={id}");
        }

        private async void OnTrabalhosTapped(object? sender, TappedEventArgs e)
        {
            if (sender is VisualElement toque) await Animacoes.ToqueAsync(toque);
            await Shell.Current.GoToAsync("Trabalhos");
        }

        private async void OnTrabalhosClicked(object? sender, EventArgs e) => await Shell.Current.GoToAsync("Trabalhos");

        private async void OnResumoTapped(object? sender, TappedEventArgs e)
        {
            if (sender is VisualElement toque) await Animacoes.ToqueAsync(toque);
            if ((sender as BindableObject)?.BindingContext is DisciplinaItem { Valor.Length: > 0 } item)
                await Shell.Current.GoToAsync(item.Valor);
        }

        private async void OnDocenteTrabalhosClicked(object? sender, EventArgs e) => await Shell.Current.GoToAsync("ProfTrabalhos");

        private async void OnAdicionarDisciplinaClicked(object? sender, EventArgs e) => await Shell.Current.GoToAsync("AdicionarDisciplina");

        private async void OnCalendarioClicked(object? sender, EventArgs e) => await Shell.Current.GoToAsync("//Calendario");
    }
}
