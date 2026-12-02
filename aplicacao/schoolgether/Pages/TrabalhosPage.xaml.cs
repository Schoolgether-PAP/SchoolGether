using schoolgether.Models;
using schoolgether.Services;

namespace schoolgether.Pages
{
    public partial class TrabalhosPage : ContentPage
    {
        private bool _entregues;

        public TrabalhosPage()
        {
            InitializeComponent();
        }

        protected override void OnAppearing()
        {
            base.OnAppearing();
            Carregar();
            _ = Animacoes.EntrarAsync(Lista);
        }

        private void Carregar()
        {
            var entregues = EscolaService.Entregues;
            var total = EscolaService.TrabalhosDoAluno.Length;
            var feitos = EscolaService.TrabalhosDoAluno.Count(t => entregues.Contains(t.Id));
            ResumoLabel.Text = $"{feitos} de {total} entregues · {total - feitos} por entregar";
            _ = Barra.ProgressTo(total == 0 ? 0 : (double)feitos / total, 500, Easing.CubicOut);

            PorEntregarBtn.StyleClass = new[] { _entregues ? "SegmentoInativo" : "SegmentoAtivo" };
            EntreguesBtn.StyleClass = new[] { _entregues ? "SegmentoAtivo" : "SegmentoInativo" };

            // MaterialItem reutilizado: MostrarLigacao = urgente (etiqueta avermelhada)
            var itens = EscolaService.TrabalhosDoAluno
                .Where(t => entregues.Contains(t.Id) == _entregues)
                .OrderBy(t => t.Entrega ?? DateTime.MaxValue)
                .Select(t =>
                {
                    var (prazo, urgente) = EscolaService.Prazo(t.Entrega);
                    var quando = t.Entrega is { } d ? $" · {d:dd/MM HH:mm}" : string.Empty;
                    var sub = TarefasService.SubmissaoDe(t.Id);
                    var naApp = TarefasService.TemPerguntas(t.Id);
                    var notaProf = ProfessorService.NotaManual(t.Id, AuthService.Aluno.Nome);
                    var estado = sub is not null ? $"Nota {EscolaService.Formatar(TarefasService.Nota(sub))}"
                        : _entregues && notaProf is { } np ? $"Nota {EscolaService.Formatar(np)}"
                        : _entregues ? "Entregue" : prazo;
                    var botao = naApp
                        ? (sub is not null ? "Ver correção e estatísticas" : "Fazer o trabalho na app")
                        : (_entregues ? "Desfazer entrega" : "Marcar como entregue");
                    var descricao = naApp && sub is null ? $"{t.Descricao}\n📝 {TarefasService.Perguntas[t.Id].Length} perguntas, respondes aqui e envias no fim." : t.Descricao;
                    return new MaterialItem(t.Id, $"{t.Disciplina}{quando}", t.Titulo, descricao, null, estado, botao,
                        !_entregues && urgente && sub is null, true);
                })
                .ToList();

            BindableLayout.SetItemsSource(Lista, itens);
            VazioCard.IsVisible = itens.Count == 0;
            VazioCard.Title = _entregues ? "Ainda nada entregue" : "Tudo em dia";
            VazioCard.Description = _entregues ? "Quando marcares um trabalho como entregue, aparece aqui." : "Não tens trabalhos por entregar.";
        }

        private async void OnAlternarClicked(object? sender, EventArgs e)
        {
            if ((sender as BindableObject)?.BindingContext is not MaterialItem item)
                return;

            // trabalhos com perguntas fazem-se na app; depois de enviados mostram a correção
            if (TarefasService.TemPerguntas(item.Id))
            {
                await Shell.Current.GoToAsync(TarefasService.SubmissaoDe(item.Id) is null ? $"FazerTrabalho?id={item.Id}" : $"Correcao?id={item.Id}");
                return;
            }

            // o cartão desliza para fora antes de mudar de lista
            if (sender is Element el && el.Parent?.Parent is VisualElement cartao)
                await Task.WhenAll(cartao.FadeToAsync(0, 220), cartao.TranslateToAsync(60, 0, 220, Easing.CubicIn));

            EscolaService.AlternarEntregue(item.Id);
            SemanticScreenReader.Announce(_entregues ? "Entrega desfeita" : "Marcado como entregue");
            Carregar();
        }

        private void OnPorEntregarClicked(object? sender, EventArgs e) { _entregues = false; Carregar(); _ = Animacoes.EntrarAsync(Lista); }

        private void OnEntreguesClicked(object? sender, EventArgs e) { _entregues = true; Carregar(); _ = Animacoes.EntrarAsync(Lista); }
    }
}
