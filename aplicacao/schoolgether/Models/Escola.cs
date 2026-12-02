namespace schoolgether.Models
{
    public record Disciplina(string Nome, string Professor);

    public record Turma(string Id, string Nome, string Curso, string Ano, string AnoLetivo, Disciplina[] Disciplinas, int NumeroAlunos);

    public class MaterialEscolar
    {
        public int Id { get; set; }
        public string TurmaId { get; set; } = string.Empty;
        public string Disciplina { get; set; } = string.Empty;
        public string Titulo { get; set; } = string.Empty;
        public string Descricao { get; set; } = string.Empty;
        public string? Ligacao { get; set; }
        public bool Publicado { get; set; }
        public string AnoLetivo { get; set; } = string.Empty;
        public string Autor { get; set; } = string.Empty;
        public DateTime CriadoEm { get; set; }
    }

    public record Evento(int Id, DateTime Inicio, DateTime Fim, string Titulo, string Local, string Descricao, bool Publicado);

    public record Nota(string Disciplina, string Tipo, double Valor, DateTime Data);

    public record Objetivo(string Titulo, int Progresso);

    // Itens já formatados para os ecrãs
    public record TurmaItem(string Id, string Curso, string Nome, string Detalhe, string[] Disciplinas);

    public record MaterialItem(
        int Id,
        string Cabecalho,
        string Titulo,
        string Descricao,
        string? Ligacao,
        string Estado,
        string BotaoEstado,
        bool MostrarLigacao,
        bool MostrarEstado)
    {
        public bool TemDescricao => Descricao.Length > 0;
    }

    public record EventoItem(int Id, string Dia, string Horas, string Titulo, string Detalhe);

    public record DisciplinaItem(string Nome, string Detalhe, string Valor);

    public record ObjetivoItem(string Titulo, double Progresso, string Percentagem);
}
