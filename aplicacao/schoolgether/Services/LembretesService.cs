#if ANDROID
using Android.App;
using Android.Content;
#endif

namespace schoolgether.Services
{
    /// <summary>Lembretes de prazo para o aluno: uma notificação 24 h antes de cada entrega (ou 2 h antes, se já faltar menos de um dia).
    /// No Android usa o AlarmManager do sistema, por isso o lembrete aparece mesmo com a app fechada.</summary>
    public static class LembretesService
    {
        private const string AtivosKey = "lembretes_ativos";
        private const string PedidoKey = "lembretes_permissao_pedida";

        public static bool Ativos
        {
            get => Preferences.Default.Get(AtivosKey, true);
            set { Preferences.Default.Set(AtivosKey, value); Agendar(); }
        }

        /// <summary>Pede autorização para notificações (Android 13+), só uma vez. Quem decide é a pessoa, no aviso do sistema.</summary>
        public static async Task PedirPermissaoAsync()
        {
            if (Preferences.Default.Get(PedidoKey, false)) return;
            Preferences.Default.Set(PedidoKey, true);
            try
            {
                if (await Permissions.CheckStatusAsync<Permissions.PostNotifications>() != PermissionStatus.Granted)
                    await Permissions.RequestAsync<Permissions.PostNotifications>();
            }
            catch (Exception ex)
            {
                LogService.Aviso("Lembretes", $"Não foi possível pedir autorização: {ex.GetType().Name}");
            }
        }

        /// <summary>Quando o lembrete de um trabalho deve tocar, ou null se já não faz sentido.</summary>
        public static DateTime? Quando(EscolaService.Trabalho t)
        {
            if (t.Entrega is not { } entrega || entrega <= DateTime.Now) return null;
            var umDia = entrega.AddHours(-24);
            if (umDia > DateTime.Now) return umDia;
            var duasHoras = entrega.AddHours(-2);
            return duasHoras > DateTime.Now ? duasHoras : null;
        }

        /// <summary>Volta a marcar os lembretes de todos os trabalhos por entregar (e desmarca os outros).</summary>
        public static void Agendar()
        {
            try
            {
                if (SessionService.Current?.Role != "aluno" || !Ativos) { CancelarTodos(); return; }
                var entregues = EscolaService.Entregues;
                foreach (var t in EscolaService.TrabalhosDoAluno)
                {
                    if (!entregues.Contains(t.Id) && Quando(t) is { } quando)
                        Marcar(t.Id, quando, $"⏰ {t.Titulo}", $"{t.Disciplina} · entrega {EscolaService.Prazo(t.Entrega).Texto} ({t.Entrega:dd/MM HH:mm})");
                    else
                        Cancelar(t.Id);
                }
            }
            catch (Exception ex)
            {
                LogService.Aviso("Lembretes", $"Não foi possível marcar os lembretes: {ex.GetType().Name}");
            }
        }

        public static void CancelarTodos()
        {
            try { foreach (var t in EscolaService.Trabalhos) Cancelar(t.Id); }
            catch (Exception ex) { LogService.Aviso("Lembretes", $"Não foi possível cancelar: {ex.GetType().Name}"); }
        }

#if ANDROID
        private static PendingIntent? Intencao(int id, string? titulo, string? texto, PendingIntentFlags extra)
        {
            var ctx = Platform.AppContext;
            var intent = new Intent(ctx, typeof(LembreteReceiver));
            intent.PutExtra("id", id);
            if (titulo is not null) intent.PutExtra("titulo", titulo);
            if (texto is not null) intent.PutExtra("texto", texto);
            return PendingIntent.GetBroadcast(ctx, 7000 + id, intent, PendingIntentFlags.Immutable | extra);
        }

        private static AlarmManager? Alarmes => Platform.AppContext.GetSystemService(Context.AlarmService) as AlarmManager;

        private static void Marcar(int id, DateTime quando, string titulo, string texto)
        {
            if (Intencao(id, titulo, texto, PendingIntentFlags.UpdateCurrent) is not { } pi) return;
            Alarmes?.SetAndAllowWhileIdle(AlarmType.RtcWakeup, new DateTimeOffset(quando).ToUnixTimeMilliseconds(), pi);
        }

        private static void Cancelar(int id)
        {
            if (Intencao(id, null, null, PendingIntentFlags.NoCreate) is { } pi)
            {
                Alarmes?.Cancel(pi);
                pi.Cancel();
            }
        }
#else
        // noutras plataformas os lembretes ficam só dentro da app (cartão «Atenção ao prazo»)
        private static void Marcar(int id, DateTime quando, string titulo, string texto) { }
        private static void Cancelar(int id) { }
#endif
    }
}
