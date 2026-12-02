using System.Security.Cryptography;
using System.Text;
using schoolgether.Models;

namespace schoolgether.Services
{
    // Autenticação de DEMONSTRAÇÃO: as contas guardam só o hash SHA-256 de
    // "schoolgether:v1:<e-mail>:<palavra-passe>", nunca a palavra-passe. As contas de teste estão em
    // docs/contas-demo.md. Num sistema real a validação é feita no servidor.
    public static class AuthService
    {
        private const string Sal = "schoolgether:v1";

        public static readonly Conta Aluno = new("aluno", "Aluno de Exemplo", "aluno@exemplo.test");
        public static readonly Conta Docente = new("docente", "Docente de Exemplo", "docente@exemplo.test");
        public static readonly Conta Instituicao = new("instituicao", "Escola de Exemplo", "instituicao@exemplo.test");
        public static readonly Conta Suporte = new("suporte", "Equipa de Suporte", "suporte@exemplo.test");

        private static readonly (Conta Conta, string Hash)[] Contas =
        {
            (Aluno, "239b2cb319a803bd39881d78d79ca9224d92c5e7a0795a0dc54d676ccbb6225e"),
            (Docente, "35b989b45ed51d1d94fb51e8baf0574d66b6a454b83ec6d79b1551cd09a44e4a"),
            (Instituicao, "7d2eed5fca8253cf934e2da8842c12be7a7528be54c4caeee887f14adaff9464"),
            (Suporte, "31e01c8340d1dc465473e64c03ac9d6e3f09c0caa7759a1168d4f0a32f0c38d7")
        };

        public static Conta? Entrar(string? email, string? senha)
        {
            var normalizado = (email ?? string.Empty).Trim().ToLowerInvariant();
            if (normalizado.Length == 0 || string.IsNullOrEmpty(senha))
                return null;

            var bytes = SHA256.HashData(Encoding.UTF8.GetBytes($"{Sal}:{normalizado}:{senha}"));
            var hash = Convert.ToHexString(bytes).ToLowerInvariant();

            return Contas.FirstOrDefault(c => c.Conta.Email == normalizado && c.Hash == hash).Conta;
        }
    }
}
