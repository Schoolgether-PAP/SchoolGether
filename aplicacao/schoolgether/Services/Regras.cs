using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace schoolgether.Services
{
    /// <summary>
    /// Regras de cálculo da app, sem dependências do MAUI: médias, prazos, alunos em risco, lembretes,
    /// chaves por conta e CSV. Ficam aqui sozinhas para poderem ser testadas (projeto schoolgether.Tests).
    /// </summary>
    public static class Regras
    {
        public static readonly CultureInfo Pt = CultureInfo.GetCultureInfo("pt-PT");

        /// <summary>Nota positiva a partir de 9,5 (escala de 0 a 20).</summary>
        public const double Positiva = 9.5;

        /// <summary>Média arredondada a uma casa decimal (0,05 sobe), ou null sem valores.</summary>
        public static double? Media(IEnumerable<double> valores)
        {
            var lista = valores.ToList();
            return lista.Count == 0 ? null : Math.Round(lista.Average() * 10, MidpointRounding.AwayFromZero) / 10;
        }

        /// <summary>Número com no máximo uma casa decimal e vírgula portuguesa: 14,5 · 15.</summary>
        public static string Formatar(double valor) => valor.ToString("0.#", Pt);

        /// <summary>Precisa de atenção: média negativa ou dois ou mais trabalhos em falta.</summary>
        public static bool EmRisco(double? media, int emFalta) => media is < Positiva || emFalta >= 2;

        /// <summary>"em 2 dias", "amanhã", "hoje", "atrasado há 1 dia"; urgente se faltar menos de 48 h ou estiver atrasado.</summary>
        public static (string Texto, bool Urgente) Prazo(DateTime? entrega, DateTime agora)
        {
            if (entrega is not { } data) return ("Sem data", false);
            var falta = data - agora;
            var dias = (data.Date - agora.Date).Days;
            if (falta < TimeSpan.Zero)
            {
                var atraso = Math.Max(1, -dias);
                return (dias == 0 ? "atrasado hoje" : $"atrasado há {atraso} {(atraso == 1 ? "dia" : "dias")}", true);
            }
            return dias switch { 0 => ("hoje", true), 1 => ("amanhã", true), _ => ($"em {dias} dias", falta < TimeSpan.FromHours(48)) };
        }

        /// <summary>"agora mesmo", "há 5 min", "há 3 h", "ontem", "há 4 dias" ou a data.</summary>
        public static string QuandoTexto(DateTime quando, DateTime agora)
        {
            var diferenca = agora - quando;
            if (diferenca < TimeSpan.FromMinutes(1)) return "agora mesmo";
            if (diferenca < TimeSpan.FromHours(1)) return $"há {(int)diferenca.TotalMinutes} min";
            if (diferenca < TimeSpan.FromHours(24)) return $"há {(int)diferenca.TotalHours} h";
            var dias = (agora.Date - quando.Date).Days;
            return dias <= 1 ? "ontem" : dias < 30 ? $"há {dias} dias" : quando.ToString("dd/MM/yyyy");
        }

        /// <summary>Separador de dia no chat: "Hoje", "Ontem" ou a data.</summary>
        public static string DiaTexto(DateTime dia, DateTime agora) => (agora.Date - dia.Date).Days switch
        {
            0 => "Hoje",
            1 => "Ontem",
            _ => dia.ToString(dia.Year == agora.Year ? "d 'de' MMMM" : "dd/MM/yyyy", Pt)
        };

        /// <summary>Mensagens dos outros que chegaram depois da última leitura.</summary>
        public static int PorLer(IEnumerable<(DateTime Quando, bool Minha)> mensagens, DateTime visto) =>
            mensagens.Count(m => !m.Minha && m.Quando > visto);

        /// <summary>Quando deve tocar o lembrete de uma entrega: 24 h antes, ou 2 h antes se já faltar menos de um dia; null se já não faz sentido.</summary>
        public static DateTime? Lembrete(DateTime? entrega, DateTime agora)
        {
            if (entrega is not { } data || data <= agora) return null;
            var umDia = data.AddHours(-24);
            if (umDia > agora) return umDia;
            var duasHoras = data.AddHours(-2);
            return duasHoras > agora ? duasHoras : null;
        }

        /// <summary>Chave de armazenamento própria de uma conta: a base mais os primeiros 12 carateres do SHA-256 do email.
        /// O email nunca fica escrito na chave.</summary>
        public static string ChaveConta(string baseChave, string email)
        {
            var hash = SHA256.HashData(Encoding.UTF8.GetBytes(email.Trim().ToLowerInvariant()));
            return $"{baseChave}_{Convert.ToHexString(hash)[..12]}";
        }

        /// <summary>Campo de CSV com separador «;»: entre aspas se tiver «;», aspas ou mudança de linha.</summary>
        public static string CampoCsv(string? s)
        {
            s ??= string.Empty;
            return s.IndexOfAny(new[] { ';', '"', '\n', '\r' }) >= 0 ? $"\"{s.Replace("\"", "\"\"")}\"" : s;
        }

        /// <summary>Linhas de CSV (separador «;», fim de linha CRLF), para abrir no Excel português.</summary>
        public static string Csv(IEnumerable<IEnumerable<string?>> linhas) =>
            string.Join("\r\n", linhas.Select(l => string.Join(';', l.Select(CampoCsv))));

        /// <summary>Percentagem inteira (0 se o total for 0).</summary>
        public static int Percentagem(int parte, int total) => total <= 0 ? 0 : (int)Math.Round(100.0 * parte / total, MidpointRounding.AwayFromZero);
    }
}
