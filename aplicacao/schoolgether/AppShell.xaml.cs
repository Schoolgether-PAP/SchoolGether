using schoolgether.Services;

namespace schoolgether
{
    public partial class AppShell : Shell
    {
        public AppShell()
        {
            InitializeComponent();
            Routing.RegisterRoute("Melhorar", typeof(Pages.MelhorarPage));
            Routing.RegisterRoute("EntregarTrabalho", typeof(Pages.EntregarTrabalhoPage));
            Routing.RegisterRoute("AvisosAluno", typeof(Pages.AvisosAlunoPage));
            Routing.RegisterRoute("Duvidas", typeof(Pages.DuvidasPage));
            Routing.RegisterRoute("DuvidasDocente", typeof(Pages.DuvidasDocentePage));
            Routing.RegisterRoute("Mensagens", typeof(Pages.MensagensPage));
            Routing.RegisterRoute("Chat", typeof(Pages.ChatPage));
            Routing.RegisterRoute("TurmaDocente", typeof(Pages.TurmaDocentePage));
            Routing.RegisterRoute("AlunoDocente", typeof(Pages.AlunoDocentePage));
            Routing.RegisterRoute("Pauta", typeof(Pages.PautaPage));
            Routing.RegisterRoute("DocenteResumo", typeof(Pages.DocenteResumoPage));
            Routing.RegisterRoute("ProporEvento", typeof(Pages.ProporEventoPage));
            Routing.RegisterRoute("EventosPropostos", typeof(Pages.EventosPropostosPage));
            Routing.RegisterRoute("MeusManuais", typeof(Pages.MeusManuaisPage));
            Routing.RegisterRoute("EditarManual", typeof(Pages.EditarManualPage));
            Routing.RegisterRoute("Manual", typeof(Pages.ManualPage));
            Routing.RegisterRoute("ManualLeitor", typeof(Pages.ManualLeitorPage));
            Routing.RegisterRoute("PerfilConta", typeof(Pages.PerfilPage));
            Routing.RegisterRoute("TurmaDetalhe", typeof(Pages.TurmaDetalhePage));
            Routing.RegisterRoute("MaterialDetalhe", typeof(Pages.MaterialDetalhePage));
            Routing.RegisterRoute("NovoMaterial", typeof(Pages.NovoMaterialPage));
            Routing.RegisterRoute("Biblioteca", typeof(Pages.BibliotecaPage));
            Routing.RegisterRoute("PublicarLivro", typeof(Pages.PublicarLivroPage));
            Routing.RegisterRoute("EditarProfessor", typeof(Pages.EditarProfessorPage));
            Routing.RegisterRoute("EditarAluno", typeof(Pages.EditarAlunoPage));
            Routing.RegisterRoute("Trabalhos", typeof(Pages.TrabalhosPage));
            Routing.RegisterRoute("FazerTrabalho", typeof(Pages.FazerTrabalhoPage));
            Routing.RegisterRoute("Correcao", typeof(Pages.CorrecaoPage));
            Routing.RegisterRoute("AdicionarDisciplina", typeof(Pages.AdicionarDisciplinaPage));
            Routing.RegisterRoute("ProfTrabalhos", typeof(Pages.ProfTrabalhosPage));
            Routing.RegisterRoute("ProfTrabalho", typeof(Pages.ProfTrabalhoPage));
            Routing.RegisterRoute("CriarTrabalho", typeof(Pages.CriarTrabalhoPage));
            Routing.RegisterRoute("Avisos", typeof(Pages.AvisosPage));
            Routing.RegisterRoute("ProfOpcionais", typeof(Pages.ProfOpcionaisPage));
            Routing.RegisterRoute("Offline", typeof(Pages.OfflinePage));
            Routing.RegisterRoute("Leitor", typeof(Pages.LeitorPage));
            Routing.RegisterRoute("Progresso", typeof(Pages.ProgressoPage));
            Routing.RegisterRoute("Conquistas", typeof(Pages.ConquistasPage));
            Routing.RegisterRoute("Portefolio", typeof(Pages.PortefolioPage));
            Routing.RegisterRoute("RedePartilha", typeof(Pages.RedePartilhaPage));
            Routing.RegisterRoute("Plano", typeof(Pages.PlanoPage));
            Routing.RegisterRoute("Sancoes", typeof(Pages.SancoesPage));
            Routing.RegisterRoute("SuporteOpiniao", typeof(Pages.SuporteOpiniaoPage));
            Routing.RegisterRoute("Ajuda", typeof(Pages.PedidosAjudaPage));
            Routing.RegisterRoute("DesempenhoEscola", typeof(Pages.DesempenhoEscolaPage));
            Routing.RegisterRoute("Privacidade", typeof(Pages.PrivacidadePage));
            Routing.RegisterRoute("CalendarioEscola", typeof(Pages.CalendarioPage));

            // registos técnicos: cada mudança de página fica no log (só o caminho, sem dados pessoais)
            Navigated += (_, e) =>
            {
                LogService.Info("Navegação", e.Current?.Location.OriginalString ?? "?");
#if ANDROID
                (Platform.CurrentActivity as MainActivity)?.AjustarBarraDeEstado();
#endif
            };

            // A app começa sempre pela animação (IntroPage), que decide se vai para o login ou para a área do utilizador.
            if (SessionService.Current?.Role is not ("aluno" or "docente" or "instituicao" or "suporte"))
                SessionService.Clear();
        }

        public static string RotaInicial(string role) => role switch { "instituicao" => "//Painel", "suporte" => "//Suporte", _ => "//Turmas" };

        /// <summary>Vai para a área da conta e, se o aviso de privacidade ainda não foi aceite, mostra-o por cima.</summary>
        public static async Task EntrarAsync(string role, bool animar = true)
        {
            await Current.GoToAsync(RotaInicial(role), animar);
            if (PrivacidadeService.PorAceitar)
                await Current.GoToAsync("Privacidade?modo=aceitar");
        }

        public static string RotaPerfil => SessionService.Current?.Role switch { "instituicao" => "//PerfilEscola", "suporte" => "PerfilConta", _ => "//Perfil" };
    }
}
