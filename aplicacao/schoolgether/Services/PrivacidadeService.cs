using System.Text.Json;

namespace schoolgether.Services
{
    /// <summary>
    /// Privacidade (RGPD): aceitação do aviso de privacidade por conta, exportação e apagamento dos dados
    /// guardados neste dispositivo. Quando o aviso muda de versão, volta a ser pedido.
    /// </summary>
    public static class PrivacidadeService
    {
        public const string Versao = "2026-12.2";

        /// <summary>Idade a partir da qual um aluno pode consentir sozinho em serviços digitais (Lei 58/2019, art. 16.º).</summary>
        public const int IdadeConsentimento = 13;

        private static string? ChaveAceite => SessionService.Current is { } c ? Regras.ChaveConta($"privacidade_{Versao}", c.Email) : null;

        public static DateTime? AceiteEm =>
            ChaveAceite is { } k && Preferences.Default.Get(k, 0L) is > 0 and var t ? new DateTime(t) : null;

        /// <summary>Precisa de mostrar o aviso: conta com sessão iniciada que ainda não aceitou esta versão (o suporte não precisa).</summary>
        public static bool PorAceitar => SessionService.Current is { Role: not "suporte" } && AceiteEm is null;

        public static void Aceitar()
        {
            if (ChaveAceite is { } k) Preferences.Default.Set(k, DateTime.Now.Ticks);
            LogService.Info("Privacidade", $"Aviso de privacidade {Versao} aceite");
        }

        /// <summary>Cria um ficheiro JSON com os dados desta conta neste dispositivo e abre a partilha.</summary>
        public static async Task ExportarAsync()
        {
            var conta = SessionService.Current ?? throw new InvalidOperationException("Sem sessão.");
            var dados = new Dictionary<string, object?>
            {
                ["exportadoEm"] = DateTime.Now,
                ["avisoDePrivacidade"] = new { Versao, AceiteEm },
                ["conta"] = new { conta.Nome, conta.Email, Papel = conta.Rotulo },
                ["perfil"] = new { Estado = PerfilService.EstadoAtual.Nome, PerfilService.Mensagem, TemFoto = PerfilService.Foto is not null },
                ["mensagens"] = ChatService.Exportar(),
                ["pedidosDeAjuda"] = AjudaService.Meus.Select(p => new { p.Categoria, p.Criado, Estado = p.Estado.ToString(), p.Mensagens })
            };
            switch (conta.Role)
            {
                case "aluno":
                    dados["trabalho"] = AlunoService.DadosDaConta();
                    break;
                case "docente":
                    var eu = EscolaService.NomeDocenteAtual;
                    dados["trabalhosCriados"] = ProfessorService.Criados.Select(t => new { t.Titulo, t.TurmaId, t.Disciplina, t.Entrega });
                    dados["avisosPublicados"] = ProfessorService.AvisosPublicados.Where(a => a.Autor == eu);
                    dados["eventosPropostos"] = ProfessorService.Propostas.Where(p => p.Autor == eu).Select(p => new { p.Titulo, p.Inicio, Estado = p.Estado.ToString() });
                    dados["manuais"] = ManuaisService.Criados.Select(m => m.Manual.Titulo);
                    break;
            }

            var caminho = Path.Combine(FileSystem.CacheDirectory, $"schoolgether-os-meus-dados-{DateTime.Now:yyyyMMdd}.json");
            await File.WriteAllTextAsync(caminho, JsonSerializer.Serialize(dados, new JsonSerializerOptions
            {
                WriteIndented = true,
                Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping
            }));
            await Share.Default.RequestAsync(new ShareFileRequest { Title = "Os meus dados SchoolGether", File = new ShareFile(caminho) });
            LogService.Info("Privacidade", "Dados da conta exportados");
        }

        /// <summary>Apaga os dados pessoais desta conta neste dispositivo e termina a sessão.
        /// Os registos que pertencem à escola (pautas, avisos, trabalhos publicados) não são apagados aqui:
        /// esse pedido é feito à escola, responsável por esses dados.</summary>
        public static void ApagarDestaConta()
        {
            if (SessionService.Current is not { } conta) return;
            if (conta.Role == "aluno") AlunoService.ApagarDadosDaConta();
            PerfilService.ApagarTudo();
            if (ChaveAceite is { } k) Preferences.Default.Remove(k);
            LogService.Info("Privacidade", $"Dados pessoais de uma conta ({conta.Rotulo}) apagados deste dispositivo");
            SessionService.Clear();
        }
    }
}
