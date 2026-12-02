namespace schoolgether.Models
{
    public record UserProfile(string Nome, string Perfil, string Instituicao, string Email)
    {
        public bool PodePublicar => Perfil == "Docente";

        public static UserProfile FromConta(Conta conta) => new(conta.Nome, conta.Rotulo, "Escola de Exemplo", conta.Email);
    }
}
