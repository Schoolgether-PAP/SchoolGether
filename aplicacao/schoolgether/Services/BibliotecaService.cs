using SQLite;
using schoolgether.Models;

namespace schoolgether.Services
{
    public class BibliotecaService
    {
        public static readonly string[] Licencas = { "Acesso aberto", "Creative Commons", "Licença da instituição" };

        private readonly SemaphoreSlim _arranque = new(1, 1);
        private SQLiteAsyncConnection? _db;

        public async Task<IReadOnlyList<LivroItem>> ListarCatalogoAsync(string? pesquisa = null)
        {
            var db = await ObterBaseAsync();
            var livros = await db.Table<Livro>().ToListAsync();
            var naEstante = await ObterIdsDaEstanteAsync(db);

            return Filtrar(livros, pesquisa)
                .Select(livro => new LivroItem(livro, naEstante.Contains(livro.Id)))
                .ToList();
        }

        public async Task<IReadOnlyList<LivroItem>> ListarEstanteAsync(string? pesquisa = null)
        {
            var db = await ObterBaseAsync();
            var livros = await db.Table<Livro>().ToListAsync();
            var naEstante = await ObterIdsDaEstanteAsync(db);

            return Filtrar(livros.Where(livro => naEstante.Contains(livro.Id)), pesquisa)
                .Select(livro => new LivroItem(livro, true))
                .ToList();
        }

        public async Task AdicionarAEstanteAsync(int livroId)
        {
            var db = await ObterBaseAsync();
            await db.InsertOrReplaceAsync(new EstanteItem { LivroId = livroId });
        }

        public async Task RemoverDaEstanteAsync(int livroId)
        {
            var db = await ObterBaseAsync();
            await db.ExecuteAsync("DELETE FROM Estante WHERE LivroId = ?", livroId);
        }

        public async Task<Livro> PublicarAsync(NovoLivro dados, FileResult? capa, FileResult? ficheiro)
        {
            var db = await ObterBaseAsync();

            var livro = new Livro
            {
                Titulo = dados.Titulo,
                Autor = dados.Autor,
                UnidadeCurricular = dados.UnidadeCurricular,
                Licenca = dados.Licenca,
                CaminhoCapa = await CopiarParaAppAsync(capa),
                CaminhoFicheiro = await CopiarParaAppAsync(ficheiro),
                Origem = OrigemLivro.Docente
            };

            await db.InsertAsync(livro);
            return livro;
        }

        private static IEnumerable<Livro> Filtrar(IEnumerable<Livro> livros, string? pesquisa)
        {
            var texto = pesquisa?.Trim();
            var resultado = string.IsNullOrEmpty(texto)
                ? livros
                : livros.Where(livro =>
                    livro.Titulo.Contains(texto, StringComparison.OrdinalIgnoreCase)
                    || livro.Autor.Contains(texto, StringComparison.OrdinalIgnoreCase)
                    || livro.UnidadeCurricular.Contains(texto, StringComparison.OrdinalIgnoreCase));

            return resultado.OrderByDescending(livro => livro.Id);
        }

        private static async Task<HashSet<int>> ObterIdsDaEstanteAsync(SQLiteAsyncConnection db)
        {
            var itens = await db.Table<EstanteItem>().ToListAsync();
            return itens.Select(item => item.LivroId).ToHashSet();
        }

        private static async Task<string?> CopiarParaAppAsync(FileResult? origem)
        {
            if (origem is null)
                return null;

            var pasta = Path.Combine(FileSystem.AppDataDirectory, "livros");
            Directory.CreateDirectory(pasta);

            var destino = Path.Combine(pasta, $"{Guid.NewGuid():N}{Path.GetExtension(origem.FileName)}");

            await using var entrada = await origem.OpenReadAsync();
            await using var saida = File.Create(destino);
            await entrada.CopyToAsync(saida);

            return destino;
        }

        private async Task<SQLiteAsyncConnection> ObterBaseAsync()
        {
            if (_db is not null)
                return _db;

            await _arranque.WaitAsync();
            try
            {
                if (_db is not null)
                    return _db;

                var caminho = Path.Combine(FileSystem.AppDataDirectory, "schoolgether.db3");
                var db = new SQLiteAsyncConnection(caminho);

                await db.CreateTableAsync<Livro>();
                await db.CreateTableAsync<EstanteItem>();

                if (await db.Table<Livro>().CountAsync() == 0)
                    await db.InsertAllAsync(LivrosDeExemplo());

                _db = db;
                return db;
            }
            finally
            {
                _arranque.Release();
            }
        }

        // Conteúdo fictício para demonstração.
        private static IEnumerable<Livro> LivrosDeExemplo() => new[]
        {
            NovoExemplo("Introdução à Programação em C#", "Programação", "Acesso aberto"),
            NovoExemplo("Bases de Dados Relacionais", "Bases de Dados", "Creative Commons"),
            NovoExemplo("Redes de Computadores", "Redes", "Acesso aberto"),
            NovoExemplo("Matemática Discreta", "Matemática", "Creative Commons"),
            NovoExemplo("Empreendedorismo e Gestão", "Gestão", "Licença da instituição"),
            NovoExemplo("Acessibilidade Digital", "Interfaces", "Acesso aberto")
        };

        private static Livro NovoExemplo(string titulo, string unidadeCurricular, string licenca) => new()
        {
            Titulo = titulo,
            Autor = "Equipa SchoolGether",
            UnidadeCurricular = unidadeCurricular,
            Licenca = licenca,
            Origem = OrigemLivro.Catalogo
        };
    }
}
