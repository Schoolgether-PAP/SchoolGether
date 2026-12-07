using System.Text.Json;

namespace schoolgether.Services
{
    public enum EstadoPedido { Aberto, Respondido, Fechado }

    /// <summary>Mensagem dentro de um pedido de ajuda.</summary>
    public class MensagemAjuda
    {
        public string De { get; set; } = string.Empty;
        public bool DoSuporte { get; set; }
        public string Texto { get; set; } = string.Empty;
        public DateTime Quando { get; set; }
    }

    /// <summary>Pedido de ajuda de uma pessoa da escola à equipa de suporte, com a conversa.</summary>
    public class PedidoAjuda
    {
        public int Id { get; set; }
        public string Autor { get; set; } = string.Empty;
        public string Papel { get; set; } = string.Empty;
        public string Escola { get; set; } = string.Empty;
        public string Categoria { get; set; } = string.Empty;
        public string? InfoTecnica { get; set; }
        public DateTime Criado { get; set; }
        public EstadoPedido Estado { get; set; }
        public List<MensagemAjuda> Mensagens { get; set; } = new();
        /// <summary>O autor ainda não viu a última resposta do suporte.</summary>
        public bool RespostaPorVer { get; set; }

        public string Resumo => Mensagens.FirstOrDefault()?.Texto ?? string.Empty;
        public DateTime Ultima => Mensagens.LastOrDefault()?.Quando ?? Criado;
    }

    /// <summary>
    /// Pedidos de ajuda: qualquer pessoa da escola escreve, o suporte responde e fecha.
    /// Na demonstração ficam neste dispositivo (cifrados); com servidor passariam pela API.
    /// O pedido leva o nome e o papel, nunca o email nem a palavra-passe.
    /// </summary>
    public static class AjudaService
    {
        private const string Chave = "pedidos_ajuda";

        public static readonly string[] Categorias = { "Conta e acesso", "Trabalhos e notas", "Materiais e manuais", "Erro na app", "Sugestão", "Outro" };

        private static List<PedidoAjuda> Ler()
        {
            try { return Cofre.Ler(Chave) is { Length: > 0 } t ? JsonSerializer.Deserialize<List<PedidoAjuda>>(t) ?? new() : new(); }
            catch (JsonException) { return new(); }
        }

        private static void Gravar(List<PedidoAjuda> lista) => Cofre.Gravar(Chave, JsonSerializer.Serialize(lista));

        public static List<PedidoAjuda> Todos => Ler().OrderBy(p => p.Estado == EstadoPedido.Fechado).ThenByDescending(p => p.Ultima).ToList();

        private static string Eu => SessionService.Current?.Nome ?? "Visitante";
        private static string MeuPapel => SessionService.Current?.Rotulo ?? string.Empty;

        public static List<PedidoAjuda> Meus => Todos.Where(p => p.Autor == Eu && p.Papel == MeuPapel).ToList();

        public static int RespostasPorVer => Meus.Count(p => p.RespostaPorVer);

        public static int PorResponder => Ler().Count(p => p.Estado == EstadoPedido.Aberto);

        /// <summary>Informação técnica para o suporte: dispositivo e os últimos erros (sem dados pessoais).</summary>
        public static string InfoTecnicaAtual()
        {
            var erros = LogService.Todos.Where(l => l.Nivel is "ERRO" or "AVISO").Take(5)
                .Select(l => $"{l.Quando:dd/MM HH:mm} {l.Nivel} {l.Origem}: {l.Mensagem}");
            return string.Join("\n", new[] { LogService.Dispositivo }.Concat(erros));
        }

        public static PedidoAjuda Criar(string categoria, string texto, bool incluirTecnica)
        {
            var lista = Ler();
            var p = new PedidoAjuda
            {
                Id = lista.Select(x => x.Id).DefaultIfEmpty(0).Max() + 1,
                Autor = Eu,
                Papel = MeuPapel,
                Escola = EscolaService.Instituicao,
                Categoria = categoria,
                InfoTecnica = incluirTecnica ? InfoTecnicaAtual() : null,
                Criado = DateTime.Now,
                Estado = EstadoPedido.Aberto,
                Mensagens = { new MensagemAjuda { De = Eu, Texto = texto.Trim(), Quando = DateTime.Now } }
            };
            lista.Add(p);
            Gravar(lista);
            LogService.Info("Ajuda", $"Pedido de ajuda #{p.Id} criado ({categoria})");
            return p;
        }

        /// <summary>Junta uma mensagem à conversa. Do suporte: passa a «Respondido»; do autor: volta a «Aberto».</summary>
        public static void Escrever(int id, string texto, bool doSuporte)
        {
            var lista = Ler();
            if (lista.FirstOrDefault(p => p.Id == id) is not { } p || string.IsNullOrWhiteSpace(texto)) return;
            p.Mensagens.Add(new MensagemAjuda { De = doSuporte ? "Equipa SchoolGether" : Eu, DoSuporte = doSuporte, Texto = texto.Trim(), Quando = DateTime.Now });
            p.Estado = doSuporte ? EstadoPedido.Respondido : EstadoPedido.Aberto;
            p.RespostaPorVer = doSuporte;
            Gravar(lista);
        }

        public static void Fechar(int id, bool fechar = true)
        {
            var lista = Ler();
            if (lista.FirstOrDefault(p => p.Id == id) is not { } p) return;
            p.Estado = fechar ? EstadoPedido.Fechado : EstadoPedido.Aberto;
            Gravar(lista);
        }

        public static void MarcarVistos()
        {
            var lista = Ler();
            var mudou = false;
            foreach (var p in lista.Where(p => p.Autor == Eu && p.Papel == MeuPapel && p.RespostaPorVer)) { p.RespostaPorVer = false; mudou = true; }
            if (mudou) Gravar(lista);
        }

        public static string Estado(PedidoAjuda p) => p.Estado switch
        {
            EstadoPedido.Respondido => "💬 Respondido",
            EstadoPedido.Fechado => "✅ Resolvido",
            _ => "⏳ À espera do suporte"
        };
    }
}
