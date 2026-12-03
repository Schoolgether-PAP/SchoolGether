using Android.App;
using Android.Content;
using AndroidX.Core.App;

namespace schoolgether
{
    /// <summary>Recebe o alarme marcado pelo <see cref="Services.LembretesService"/> e mostra a notificação do prazo.</summary>
    [BroadcastReceiver(Enabled = true, Exported = false)]
    public class LembreteReceiver : BroadcastReceiver
    {
        private const string Canal = "prazos";

        public override void OnReceive(Context? context, Intent? intent)
        {
            if (context is null || intent is null) return;
            try
            {
                if (OperatingSystem.IsAndroidVersionAtLeast(26)
                    && context.GetSystemService(Context.NotificationService) is NotificationManager gestor)
                    gestor.CreateNotificationChannel(new NotificationChannel(Canal, "Prazos dos trabalhos", NotificationImportance.Default)
                    {
                        Description = "Lembra-te das entregas que estão a chegar."
                    });

                var abrir = context.PackageManager?.GetLaunchIntentForPackage(context.PackageName ?? string.Empty);
                var tocar = abrir is null ? null : PendingIntent.GetActivity(context, 0, abrir, PendingIntentFlags.Immutable | PendingIntentFlags.UpdateCurrent);

                var notificacao = new NotificationCompat.Builder(context, Canal)
                    .SetSmallIcon(Resource.Mipmap.appicon)
                    .SetContentTitle(intent.GetStringExtra("titulo") ?? "Prazo a chegar")
                    .SetContentText(intent.GetStringExtra("texto") ?? "Tens um trabalho para entregar.")
                    .SetAutoCancel(true)
                    .SetContentIntent(tocar)
                    .Build();

                NotificationManagerCompat.From(context).Notify(7000 + intent.GetIntExtra("id", 0), notificacao);
            }
            catch (Java.Lang.SecurityException)
            {
                // a pessoa não autorizou notificações: não há nada a fazer
            }
        }
    }
}
