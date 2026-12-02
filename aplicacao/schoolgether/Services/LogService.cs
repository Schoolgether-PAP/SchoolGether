using System.Text.Json;

namespace schoolgether.Services
{
    public record LogTecnico(DateTime Quando, string Nivel, string Origem, string Mensagem);

    // Registos técnicos (navegação, sessões, erros) guardados num ficheiro local, para o suporte consultar no painel.
    // Nunca guarda palavras-passe nem conteúdos dos materiais.
    public static class LogService
    {
        private const int Maximo = 400;
        private static readonly object Trinco = new();
        private static readonly string Ficheiro = Path.Combine(FileSystem.AppDataDirectory, "logs.json");
        private static List<LogTecnico>? _cache;

        public static IReadOnlyList<LogTecnico> Todos
        {
            get { lock (Trinco) return Carregar().AsEnumerable().Reverse().ToList(); }
        }

        public static void Info(string origem, string mensagem) => Registar("INFO", origem, mensagem);
        public static void Aviso(string origem, string mensagem) => Registar("AVISO", origem, mensagem);
        public static void Erro(string origem, string mensagem) => Registar("ERRO", origem, mensagem);

        public static void Registar(string nivel, string origem, string mensagem)
        {
            try
            {
                lock (Trinco)
                {
                    var lista = Carregar();
                    if (PlataformaService.EmModoSuporte) mensagem = $"[acesso assistido] {mensagem}";
                    lista.Add(new LogTecnico(DateTime.Now, nivel, origem, mensagem));
                    if (lista.Count > Maximo) lista.RemoveRange(0, lista.Count - Maximo);
                    File.WriteAllText(Ficheiro, JsonSerializer.Serialize(lista));
                }
            }
            catch (IOException) { /* registar nunca pode fazer a app falhar */ }
        }

        public static void Limpar()
        {
            lock (Trinco)
            {
                _cache = new();
                try { File.Delete(Ficheiro); } catch (IOException) { }
            }
        }

        private static List<LogTecnico> Carregar()
        {
            if (_cache is not null) return _cache;
            try { _cache = File.Exists(Ficheiro) ? JsonSerializer.Deserialize<List<LogTecnico>>(File.ReadAllText(Ficheiro)) ?? new() : new(); }
            catch (Exception e) when (e is IOException or JsonException) { _cache = new(); }
            return _cache;
        }

        public static string Dispositivo => $"{DeviceInfo.Current.Platform} {DeviceInfo.Current.VersionString} · {DeviceInfo.Current.Model} · app {AppInfo.Current.VersionString}";
    }
}
