namespace schoolgether.Models
{
    public record Conta(string Role, string Nome, string Email)
    {
        public string Rotulo => Role switch { "docente" => "Docente", "instituicao" => "Instituição", "suporte" => "Suporte SchoolGether", _ => "Aluno" };

        public string Inicial => Nome.Length > 0 ? Nome[..1].ToUpperInvariant() : "?";
    }
}
