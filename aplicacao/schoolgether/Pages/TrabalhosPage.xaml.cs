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
                    var notaProf = ProfessorService.NotaManual(t.Id, AlunoService.Nome);
                    var comentario = ProfessorService.Comentario(t.Id, AlunoService.Nome);
                    var entrega = AlunoService.EntregaDe(t.Id);
                    var rascunho = naApp && sub is null ? AlunoService.Rascunho(t.Id) : null;
                    var estado = sub is not null ? $"Nota {EscolaService.Formatar(TarefasService.Nota(sub))}"
                        : _entregues && notaProf is { } np ? $"Nota {EscolaService.Formatar(np)}"
                        : _entregues ? "Entregue" : prazo;
                    var botao = naApp
                        ? (sub is not null ? "Ver correção e estatísticas" : rascunho is not null ? $"Continuar ({rascunho.Count(r => r >= 0)}/{rascunho.Length} respondidas)" : "Fazer o trabalho na app")
                        : (_entregues ? "Ver a minha entrega" : "📤 Entregar trabalho");
                    var descricao = naApp && sub is null ? $"{t.Descricao}\n📝 {TarefasService.Perguntas[t.Id].Length} perguntas, respondes aqui e envias no fim." : t.Descricao;
                    if (entrega is not null) descricao += $"\n📎 Entregaste a {entrega.Quando:dd/MM HH:mm}" + (entrega.NomeFicheiro is { } nf ? $" · {nf}" : "");
                    if (comentario is not null) descricao += $"\n💬 Professor: «{comentario}»";
                    return new MaterialItem(t.Id, $"{t.Disciplina}{quando}", t.Titulo, descricao, null, estado, botao,
                        !_entregues && urgente && sub is null, true);
                })
                .ToList();

            BindableLayout.SetItemsSource(Lista, itens);
            VazioCard.IsVisible = itens.Count == 0;
            VazioCard.Title = _entregues ? "Ainda nada entregue" : "Tudo em dia";
            VazioCard.Description = _entregues ? "Quando entregares um trabalho, aparece aqui." : "Não tens trabalhos por entregar.";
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

            // trabalhos fora da app: entregar com texto e/ou ficheiro (ou ver o que já foi entregue)
            await Shell.Current.GoToAsync($"EntregarTrabalho?id={item.Id}");
        }

        private void OnPorEntregarClicked(object? sender, EventArgs e) { _entregues = false; Carregar(); _ = Animacoes.EntrarAsync(Lista); }

        private void OnEntreguesClicked(object? sender, EventArgs e) { _entregues = true; Carregar(); _ = Animacoes.EntrarAsync(Lista); }
    }
}
