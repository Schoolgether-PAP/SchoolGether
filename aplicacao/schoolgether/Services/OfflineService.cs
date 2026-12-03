using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using schoolgether.Models;

namespace schoolgether.Services
{
    public class CopiaOffline
    {
        public int MaterialId { get; set; }
        public string Titulo { get; set; } = string.Empty;
        public string Disciplina { get; set; } = string.Empty;
        public DateTime GuardadoEm { get; set; }
        public DateTime ExpiraEm { get; set; }
        public int Leituras { get; set; }
        public bool Expirada => DateTime.Now > ExpiraEm;
    }

    // Leitura offline protegida: o material é guardado cifrado (AES-256-GCM) dentro da pasta privada da app.
    // A chave fica no armazenamento seguro do sistema (Keystore no Android, DPAPI no Windows), por isso o ficheiro
    // não serve de nada fora da app. As cópias expiram ao fim de 30 dias e só abrem no leitor da app.
    public static class OfflineService
    {
        private const string ChaveId = "offline_chave_v1";
        private const string IndiceKey = "offline_indice";
        public const int DiasValidade = 30;
        private static readonly string Pasta = Path.Combine(FileSystem.AppDataDirectory, "offline");

        public static List<CopiaOffline> Copias
        {
            get
            {
                try { return JsonSerializer.Deserialize<List<CopiaOffline>>(Preferences.Default.Get(IndiceKey, "[]")) ?? new(); }
                catch (JsonException) { return new(); }
            }
        }

        private static void GravarIndice(List<CopiaOffline> lista) => Preferences.Default.Set(IndiceKey, JsonSerializer.Serialize(lista));

        public static bool TemCopia(int materialId) => Copias.Any(c => c.MaterialId == materialId && !c.Expirada);

        public static int TotalLeituras => Copias.Sum(c => c.Leituras);

        private static async Task<byte[]> ChaveAsync()
        {
            var guardada = await SecureStorage.Default.GetAsync(ChaveId);
            if (guardada is not null) return Convert.FromBase64String(guardada);
            var nova = RandomNumberGenerator.GetBytes(32);
            await SecureStorage.Default.SetAsync(ChaveId, Convert.ToBase64String(nova));
            return nova;
        }

        private static string Ficheiro(int id) => Path.Combine(Pasta, $"m{id}.bin");

        public static async Task GuardarAsync(MaterialEscolar m)
        {
            var texto = $"{m.Titulo}\n\n{(m.Descricao.Length > 0 ? m.Descricao : "Sem descrição.")}" +
                        (string.IsNullOrEmpty(m.Ligacao) ? string.Empty : $"\n\nLigação original: {m.Ligacao}") +
                        $"\n\n— {m.Disciplina} · partilhado por {EscolaService.Mostrar(m.Autor)} · {m.CriadoEm:dd/MM/yyyy}";

            var chave = await ChaveAsync();
            var nonce = RandomNumberGenerator.GetBytes(12);
            var claro = Encoding.UTF8.GetBytes(texto);
            var cifrado = new byte[claro.Length];
            var etiqueta = new byte[16];
            using (var aes = new AesGcm(chave, 16))
                aes.Encrypt(nonce, claro, cifrado, etiqueta, Encoding.UTF8.GetBytes($"material:{m.Id}"));

            Directory.CreateDirectory(Pasta);
            await File.WriteAllBytesAsync(Ficheiro(m.Id), nonce.Concat(etiqueta).Concat(cifrado).ToArray());

            var lista = Copias.Where(c => c.MaterialId != m.Id).ToList();
            lista.Add(new CopiaOffline { MaterialId = m.Id, Titulo = m.Titulo, Disciplina = m.Disciplina, GuardadoEm = DateTime.Now, ExpiraEm = DateTime.Now.AddDays(DiasValidade) });
            GravarIndice(lista);
            LogService.Info("Offline", $"Material {m.Id} guardado cifrado para leitura offline");
        }

        /// <summary>Decifra a cópia para o leitor. Devolve null se expirou, não existe ou foi alterada.</summary>
        public static async Task<string?> AbrirAsync(int materialId)
        {
            var lista = Copias;
            var copia = lista.FirstOrDefault(c => c.MaterialId == materialId);
            if (copia is null || copia.Expirada || !File.Exists(Ficheiro(materialId))) return null;
            try
            {
                var dados = await File.ReadAllBytesAsync(Ficheiro(materialId));
                var claro = new byte[dados.Length - 28];
                using (var aes = new AesGcm(await ChaveAsync(), 16))
                    aes.Decrypt(dados[..12], dados[28..], dados[12..28], claro, Encoding.UTF8.GetBytes($"material:{materialId}"));
                copia.Leituras++;
                GravarIndice(lista);
                return Encoding.UTF8.GetString(claro);
            }
            catch (CryptographicException)
            {
                LogService.Aviso("Offline", $"Cópia do material {materialId} não passou na verificação de integridade");
                return null;
            }
        }

        public static void Remover(int materialId)
        {
            try { File.Delete(Ficheiro(materialId)); } catch (IOException) { }
            GravarIndice(Copias.Where(c => c.MaterialId != materialId).ToList());
        }

        public static void Renovar(int materialId)
        {
            var lista = Copias;
            if (lista.FirstOrDefault(c => c.MaterialId == materialId) is { } c) c.ExpiraEm = DateTime.Now.AddDays(DiasValidade);
            GravarIndice(lista);
        }
    }
}
