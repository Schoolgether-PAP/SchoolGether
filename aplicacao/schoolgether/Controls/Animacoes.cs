namespace schoolgether
{
    // Pequenas animações partilhadas pelos ecrãs. Respeitam a opção do sistema de reduzir movimento.
    public static class Animacoes
    {
        private static bool Reduzir
        {
            get
            {
#if ANDROID
                var resolver = Android.App.Application.Context.ContentResolver;
                return resolver is not null && Android.Provider.Settings.Global.GetFloat(resolver, Android.Provider.Settings.Global.AnimatorDurationScale, 1f) == 0f;
#else
                return false;
#endif
            }
        }

        // Os filhos de um layout aparecem um a um, a subir e a ganhar opacidade
        public static async Task EntrarAsync(Layout layout, uint atraso = 55)
        {
            var filhos = layout.Children.OfType<VisualElement>().Where(v => v.IsVisible).ToList();
            if (Reduzir)
            {
                foreach (var v in filhos) { v.Opacity = 1; v.TranslationY = 0; }
                return;
            }

            foreach (var v in filhos) { v.Opacity = 0; v.TranslationY = 18; }

            var tarefas = new List<Task>();
            for (var i = 0; i < filhos.Count; i++)
            {
                var v = filhos[i];
                var espera = (int)(i * atraso);
                tarefas.Add(Task.Run(async () =>
                {
                    await Task.Delay(espera);
                    await MainThread.InvokeOnMainThreadAsync(() => Task.WhenAll(
                        v.FadeToAsync(1, 260, Easing.CubicOut),
                        v.TranslateToAsync(0, 0, 260, Easing.CubicOut)));
                }));
            }
            await Task.WhenAll(tarefas);
        }

        // Um número sobe de 0 até ao valor final
        public static void Contar(Label label, int valor, uint duracao = 700)
        {
            if (Reduzir || valor <= 0)
            {
                label.Text = valor.ToString();
                return;
            }

            label.AbortAnimation("contar");
            new Animation(v => label.Text = ((int)Math.Round(v)).ToString(), 0, valor, Easing.CubicOut)
                .Commit(label, "contar", length: duracao);
        }

        // Pequeno "pulo" ao tocar num cartão
        public static async Task ToqueAsync(VisualElement v)
        {
            if (Reduzir) return;
            await v.ScaleToAsync(0.97, 70, Easing.CubicOut);
            await v.ScaleToAsync(1, 120, Easing.CubicOut);
        }
    }

    // Os botões encolhem ligeiramente enquanto estão premidos
    public class ToqueBehavior : Behavior<Button>
    {
        protected override void OnAttachedTo(Button b)
        {
            base.OnAttachedTo(b);
            b.Pressed += Premido;
            b.Released += Largado;
        }

        protected override void OnDetachingFrom(Button b)
        {
            b.Pressed -= Premido;
            b.Released -= Largado;
            base.OnDetachingFrom(b);
        }

        private static async void Premido(object? s, EventArgs e)
        {
            if (s is Button b) await b.ScaleToAsync(0.96, 80, Easing.CubicOut);
        }

        private static async void Largado(object? s, EventArgs e)
        {
            if (s is Button b) await b.ScaleToAsync(1, 140, Easing.SpringOut);
        }
    }
}
