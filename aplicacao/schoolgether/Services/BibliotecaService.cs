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
            await SincronizarManuaisAsync(db);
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

                await SincronizarManuaisAsync(db);

                _db = db;
                return db;
            }
            finally
            {
                _arranque.Release();
            }
        }

        public const string LicencaManualDocente = "Manual do docente";

        /// <summary>Garante um livro no catálogo para cada manual (também em instalações antigas) e retira
        /// os livros de manuais de docentes que já foram apagados.</summary>
        private static async Task SincronizarManuaisAsync(SQLiteAsyncConnection db)
        {
            var livros = await db.Table<Livro>().ToListAsync();
            var titulos = livros.Select(l => l.Titulo).ToHashSet(StringComparer.OrdinalIgnoreCase);
            var licencas = new[] { "Acesso aberto", "Creative Commons" };
            var doDocente = ManuaisService.Criados.ToDictionary(c => c.Manual.Titulo, StringComparer.OrdinalIgnoreCase);

            var emFalta = ManuaisService.Todos.Where(m => !titulos.Contains(m.Titulo))
                .Select((m, i) => doDocente.TryGetValue(m.Titulo, out var c)
                    ? new Livro { Titulo = m.Titulo, Autor = c.Autor, UnidadeCurricular = m.Disciplina, Licenca = LicencaManualDocente, Origem = OrigemLivro.Docente }
                    : NovoExemplo(m.Titulo, m.Disciplina, licencas[i % 2]))
                .ToList();
            if (emFalta.Count > 0)
                await db.InsertAllAsync(emFalta);

            foreach (var velho in livros.Where(l => l.Licenca == LicencaManualDocente && !doDocente.ContainsKey(l.Titulo)))
            {
                await db.DeleteAsync(velho);
                await db.ExecuteAsync("DELETE FROM Estante WHERE LivroId = ?", velho.Id);
            }
        }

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
