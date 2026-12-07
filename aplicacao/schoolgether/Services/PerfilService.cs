namespace schoolgether.Services
{
    /// <summary>Foto, estado e mensagem do perfil de cada conta. Ficam só neste dispositivo.</summary>
    public static class PerfilService
    {
        public record Estado(string Id, string Emoji, string Nome, string Cor);

        public static readonly Estado[] Estados =
        {
            new("disponivel", "🟢", "Disponível", "#63903B"),
            new("ocupado", "🔴", "Ocupado", "#C0392B"),
            new("ausente", "🟡", "Ausente", "#E0A100"),
            new("estudar", "📚", "A estudar", "#9475B5"),
            new("invisivel", "⚪", "Invisível", "#9E97A6"),
        };

        public static event Action? Mudou;

        private static string Chave(string email) => Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(email.Trim().ToLowerInvariant())))[..16];

        private static string? Email => SessionService.Current?.Email;

        private static string CaminhoFoto(string email) => Path.Combine(FileSystem.AppDataDirectory, $"perfil_{Chave(email)}.jpg");

        public static string? Foto => Email is { } e && File.Exists(CaminhoFoto(e)) ? CaminhoFoto(e) : null;

        public static ImageSource? FotoSource => Foto is { } f ? ImageSource.FromStream(() => new MemoryStream(File.ReadAllBytes(f))) : null;

        public static Estado EstadoAtual =>
            Estados.FirstOrDefault(s => s.Id == Preferences.Default.Get($"perfil_estado_{(Email is { } e ? Chave(e) : "")}", "disponivel")) ?? Estados[0];

        public static string Mensagem => Email is { } e ? Preferences.Default.Get($"perfil_msg_{Chave(e)}", string.Empty) : string.Empty;

        public static void DefinirEstado(string id)
        {
            if (Email is not { } e) return;
            Preferences.Default.Set($"perfil_estado_{Chave(e)}", id);
            Mudou?.Invoke();
        }

        public static void DefinirMensagem(string texto)
        {
            if (Email is not { } e) return;
            Preferences.Default.Set($"perfil_msg_{Chave(e)}", texto.Trim());
            Mudou?.Invoke();
        }

        public static async Task GuardarFotoAsync(FileResult ficheiro)
        {
            if (Email is not { } e) return;
            await using var origem = await ficheiro.OpenReadAsync();
            await using var destino = File.Create(CaminhoFoto(e));
            await origem.CopyToAsync(destino);
            LogService.Info("Perfil", "Foto de perfil alterada");
            Mudou?.Invoke();
        }

        /// <summary>Apaga a foto, o estado e a mensagem desta conta neste dispositivo.</summary>
        public static void ApagarTudo()
        {
            if (Email is not { } e) return;
            if (File.Exists(CaminhoFoto(e))) File.Delete(CaminhoFoto(e));
            Preferences.Default.Remove($"perfil_estado_{Chave(e)}");
            Preferences.Default.Remove($"perfil_msg_{Chave(e)}");
            Mudou?.Invoke();
        }

        public static void RemoverFoto()
        {
            if (Email is not { } e) return;
            if (File.Exists(CaminhoFoto(e))) File.Delete(CaminhoFoto(e));
            Mudou?.Invoke();
        }
    }
}
