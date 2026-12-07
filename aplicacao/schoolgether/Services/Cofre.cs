using System.Security.Cryptography;
using System.Text;

namespace schoolgether.Services
{
    /// <summary>
    /// Cifra os dados guardados no dispositivo (notas, entregas, dúvidas, alunos da escola…) com AES-256-GCM.
    /// A chave é criada ao acaso na primeira vez e fica no SecureStorage (Android Keystore / Windows DPAPI),
    /// nunca junto dos dados. O texto cifrado começa por «sg1:»; o que ainda está em texto simples
    /// (de versões antigas) continua a ser lido e passa a cifrado na próxima gravação.
    /// </summary>
    public static class Cofre
    {
        private const string Prefixo = "sg1:";
        private const string ChaveId = "cofre_chave_v1";
        private static byte[]? _chave;
        private static readonly object Trinco = new();

        private static byte[]? Chave
        {
            get
            {
                if (_chave is not null) return _chave;
                lock (Trinco)
                {
                    if (_chave is not null) return _chave;
                    try
                    {
                        // fora da thread de interface, para não bloquear à espera do SecureStorage
                        _chave = Task.Run(async () =>
                        {
                            var guardada = await SecureStorage.Default.GetAsync(ChaveId);
                            if (guardada is not null) return Convert.FromBase64String(guardada);
                            var nova = RandomNumberGenerator.GetBytes(32);
                            await SecureStorage.Default.SetAsync(ChaveId, Convert.ToBase64String(nova));
                            return nova;
                        }).GetAwaiter().GetResult();
                    }
                    catch (Exception e)
                    {
                        // sem SecureStorage (raro): os dados ficam como estavam, a app não pode parar
                        LogService.Aviso("Cofre", $"Cifra indisponível: {e.GetType().Name}");
                    }
                    return _chave;
                }
            }
        }

        public static bool Disponivel => AesGcm.IsSupported && Chave is not null;

        /// <summary>Cifra um texto; devolve-o tal e qual se a cifra não estiver disponível.</summary>
        public static string Fechar(string texto)
        {
            if (!Disponivel) return texto;
            var dados = Encoding.UTF8.GetBytes(texto);
            var nonce = RandomNumberGenerator.GetBytes(AesGcm.NonceByteSizes.MaxSize);
            var cifrado = new byte[dados.Length];
            var etiqueta = new byte[AesGcm.TagByteSizes.MaxSize];
            using (var aes = new AesGcm(Chave!, etiqueta.Length))
                aes.Encrypt(nonce, dados, cifrado, etiqueta);
            return Prefixo + Convert.ToBase64String([.. nonce, .. etiqueta, .. cifrado]);
        }

        /// <summary>Decifra um texto do cofre. Texto sem o prefixo é devolvido como está (dados antigos).
        /// Se não for possível decifrar (outra chave, dados estragados), devolve vazio.</summary>
        public static string Abrir(string guardado)
        {
            if (!guardado.StartsWith(Prefixo, StringComparison.Ordinal)) return guardado;
            if (!Disponivel) return string.Empty;
            try
            {
                var tudo = Convert.FromBase64String(guardado[Prefixo.Length..]);
                var n = AesGcm.NonceByteSizes.MaxSize;
                var t = AesGcm.TagByteSizes.MaxSize;
                var cifrado = tudo.AsSpan(n + t);
                var dados = new byte[cifrado.Length];
                using (var aes = new AesGcm(Chave!, t))
                    aes.Decrypt(tudo.AsSpan(0, n), cifrado, tudo.AsSpan(n, t), dados);
                return Encoding.UTF8.GetString(dados);
            }
            catch (Exception e) when (e is FormatException or CryptographicException or ArgumentException)
            {
                LogService.Aviso("Cofre", $"Dados que não se conseguem abrir: {e.GetType().Name}");
                return string.Empty;
            }
        }

        /// <summary>Chaves partilhadas (iguais em todas as contas) com dados escolares ou pessoais.</summary>
        private static readonly string[] ChavesSensiveis =
        {
            "duvidas", "pedidos_ajuda", "trabalhos_criados", "notas_manuais", "comentarios_professor", "avisos_publicados",
            "eventos_propostos", "sancoes", "avaliacoes_plataforma", "acessos_suporte", "promocoes", "faturas_extra",
            "submissoes", "entregas_fora", "objetivos_aluno"
        };

        /// <summary>Cifra, uma vez, os dados que versões antigas guardaram em texto simples. Corre no arranque, fora da interface.</summary>
        public static void MigrarDadosAntigos()
        {
            const string Feito = "cofre_migrado_v1";
            if (Preferences.Default.Get(Feito, false) || !Disponivel) return;
            var n = 0;
            foreach (var chave in ChavesSensiveis)
                if (Preferences.Default.Get(chave, string.Empty) is { Length: > 0 } v && !v.StartsWith(Prefixo, StringComparison.Ordinal))
                {
                    Gravar(chave, v);
                    n++;
                }
            Preferences.Default.Set(Feito, true);
            LogService.Info("Cofre", $"Dados antigos cifrados ({n} chaves)");
        }

        // ---- atalhos para Preferences e ficheiros ----

        public static string Ler(string chave, string vazio = "") =>
            Preferences.Default.Get(chave, string.Empty) is { Length: > 0 } g && Abrir(g) is { Length: > 0 } t ? t : vazio;

        public static void Gravar(string chave, string valor) => Preferences.Default.Set(chave, Fechar(valor));

        public static string? LerFicheiro(string caminho) => File.Exists(caminho) ? Abrir(File.ReadAllText(caminho)) : null;

        public static void GravarFicheiro(string caminho, string conteudo) => File.WriteAllText(caminho, Fechar(conteudo));
    }
}
