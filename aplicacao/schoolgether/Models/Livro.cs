using SQLite;

namespace schoolgether.Models
{
    public enum OrigemLivro
    {
        Catalogo,
        Docente
    }

    public class Livro
    {
        [PrimaryKey, AutoIncrement]
        public int Id { get; set; }

        public string Titulo { get; set; } = string.Empty;

        public string Autor { get; set; } = string.Empty;

        public string UnidadeCurricular { get; set; } = string.Empty;

        public string Licenca { get; set; } = string.Empty;

        public string? CaminhoCapa { get; set; }

        public string? CaminhoFicheiro { get; set; }

        public OrigemLivro Origem { get; set; }
    }

    [Table("Estante")]
    public class EstanteItem
    {
        [PrimaryKey, AutoIncrement]
        public int Id { get; set; }

        [Unique]
        public int LivroId { get; set; }
    }

    public record NovoLivro(string Titulo, string Autor, string UnidadeCurricular, string Licenca);
}
