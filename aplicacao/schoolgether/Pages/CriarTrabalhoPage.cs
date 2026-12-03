using schoolgether.Controls;
using schoolgether.Models;
using schoolgether.Services;

namespace schoolgether.Pages
{
    /// <summary>Professor: criar um trabalho (para uma ou várias turmas) ou editar um já criado, opcionalmente com
    /// perguntas de escolha múltipla corrigidas pela app.</summary>
    [QueryProperty(nameof(TrabalhoId), "id")]
    [QueryProperty(nameof(TurmaInicial), "turma")]
    public class CriarTrabalhoPage : ContentPage
    {
        public string TrabalhoId { get; set; } = string.Empty;
        public string TurmaInicial { get; set; } = string.Empty;
        private TrabalhoCriado? _aEditar;
        private bool _preenchido;
        private readonly Label _tituloPagina = Ui.Titulo("Criar trabalho");
        private readonly Label _ajudaTurmas = Ui.Discreto("Marca uma ou mais turmas: cada uma recebe o seu trabalho.");
        private readonly Button _publicar;
        private readonly List<CheckBox> _turmasMarcadas = new();
        private readonly VerticalStackLayout _turmasArea = new() { Spacing = 4 };
        private readonly VerticalStackLayout _raiz = new();
        private readonly Entry _titulo = new() { Placeholder = "Ex.: Exercícios de vetores" };
        private readonly Editor _descricao = new() { Placeholder = "O que os alunos têm de fazer", AutoSize = EditorAutoSizeOption.TextChanges, MinimumHeightRequest = 80 };
        private readonly DatePicker _data = new() { Date = DateTime.Today.AddDays(7), MinimumDate = DateTime.Today };
        private readonly TimePicker _hora = new() { Time = new TimeSpan(23, 59, 0) };
        private readonly Switch _comPerguntas = new() { IsToggled = true };
        private readonly VerticalStackLayout _perguntasArea = new() { Spacing = 12 };
        private readonly VerticalStackLayout _perguntasLista = new() { Spacing = 10 };
        private readonly List<Pergunta> _perguntas = new();

        // formulário da pergunta
        private readonly Entry _tema = new() { Placeholder = "Ex.: Vetores" };
        private readonly Editor _enunciado = new() { Placeholder = "A pergunta", AutoSize = EditorAutoSizeOption.TextChanges, MinimumHeightRequest = 60 };
        private readonly Entry[] _opcoes = Enumerable.Range(0, 4).Select(i => new Entry { Placeholder = $"Opção {(char)('A' + i)}" }).ToArray();
        private readonly Picker _correta = new() { Title = "Resposta certa", ItemsSource = new[] { "A", "B", "C", "D" }, SelectedIndex = 0 };
        private readonly Entry _explicacao = new() { Placeholder = "Porque é que esta é a certa (aparece na correção)" };

        private readonly List<Turma> _turmas;

        public CriarTrabalhoPage()
        {
            Ui.Pagina("Criar trabalho", _raiz, this);
            _turmas = SessionService.Current is { } c ? EscolaService.TurmasDe(c).ToList() : new();
            foreach (var t in _turmas)
            {
                var caixa = new CheckBox { IsChecked = _turmas.Count == 1, VerticalOptions = LayoutOptions.Center };
                _turmasMarcadas.Add(caixa);
                var disciplina = t.Disciplinas.FirstOrDefault(d => d.Professor == EscolaService.NomeDocente)?.Nome ?? "";
                var linha = new Grid { ColumnDefinitions = { new(GridLength.Auto), new(GridLength.Star) }, ColumnSpacing = 6 };
                linha.Add(caixa, 0);
                linha.Add(new VerticalStackLayout { VerticalOptions = LayoutOptions.Center, Children = { Ui.Texto($"{t.Nome} · {disciplina}"), Ui.Discreto($"{t.Ano} · {InstituicaoService.AlunosNaTurma(t.Id)} alunos") } }, 1);
                linha.GestureRecognizers.Add(new TapGestureRecognizer { Command = new Command(() => { if (caixa.IsEnabled) caixa.IsChecked = !caixa.IsChecked; }) });
                _turmasArea.Add(linha);
            }

            _raiz.Add(_tituloPagina);
            _raiz.Add(Ui.Discreto("Os alunos da turma veem o trabalho logo a seguir. Com perguntas, a app corrige sozinha e mostra-lhes onde melhorar."));

            _raiz.Add(Ui.Rotulo("Título"));
            _raiz.Add(Ui.Campo(_titulo));
            _raiz.Add(Ui.Rotulo("Descrição"));
            _raiz.Add(Ui.Campo(_descricao));
            _raiz.Add(Ui.Rotulo("Turmas"));
            _raiz.Add(_ajudaTurmas);
            _raiz.Add(Ui.Cartao(_turmasArea));
            _raiz.Add(Ui.Rotulo("Data de entrega"));
            var datas = new Grid { ColumnDefinitions = { new(GridLength.Star), new(GridLength.Star) }, ColumnSpacing = 8 };
            datas.Add(Ui.Campo(_data), 0);
            datas.Add(Ui.Campo(_hora), 1);
            _raiz.Add(datas);

            _raiz.Add(Ui.Cartao(Ui.Linha(
                new VerticalStackLayout { Children = { Ui.Texto("Fazer na app com perguntas"), Ui.Discreto("Correção automática e estatísticas") } },
                _comPerguntas)));
            _comPerguntas.Toggled += (_, e) => _perguntasArea.IsVisible = e.Value;

            // perguntas
            _perguntasArea.Add(Ui.Subtitulo("Perguntas"));
            _perguntasArea.Add(_perguntasLista);
            var form = new VerticalStackLayout { Spacing = 8, Children = { Ui.Subtitulo("Nova pergunta"), Ui.Rotulo("Tema"), Ui.Campo(_tema), Ui.Rotulo("Pergunta"), Ui.Campo(_enunciado), Ui.Rotulo("Opções") } };
            foreach (var o in _opcoes) form.Add(Ui.Campo(o));
            form.Add(Ui.Rotulo("Resposta certa"));
            form.Add(Ui.Campo(_correta));
            form.Add(Ui.Rotulo("Explicação"));
            form.Add(Ui.Campo(_explicacao));
            form.Add(Ui.Botao("+ Adicionar esta pergunta", AdicionarPerguntaAsync, contorno: true));
            _perguntasArea.Add(Ui.Cartao(form));
            _raiz.Add(_perguntasArea);

            _publicar = Ui.Botao("Publicar trabalho", PublicarAsync);
            _raiz.Add(_publicar);
            MostrarPerguntas();
        }

        protected override void OnAppearing()
        {
            base.OnAppearing();
            if (_preenchido) return;
            _preenchido = true;

            var marcar = _turmas.FindIndex(t => t.Id == TurmaInicial);
            if (marcar >= 0) _turmasMarcadas[marcar].IsChecked = true;

            if (!int.TryParse(TrabalhoId, out var id) || ProfessorService.Criados.FirstOrDefault(c => c.Id == id) is not { } t) return;

            // modo de edição: preenche o formulário com o trabalho guardado
            _aEditar = t;
            Title = "Editar trabalho";
            _tituloPagina.Text = "Editar trabalho";
            _publicar.Text = "Guardar alterações";
            _titulo.Text = t.Titulo;
            _descricao.Text = t.Descricao;
            if (t.Entrega is { } d)
            {
                _data.MinimumDate = d.Date < DateTime.Today ? d.Date : DateTime.Today;
                _data.Date = d.Date;
                _hora.Time = d.TimeOfDay;
            }
            for (var i = 0; i < _turmas.Count; i++)
            {
                _turmasMarcadas[i].IsChecked = _turmas[i].Id == t.TurmaId;
                _turmasMarcadas[i].IsEnabled = false;
            }
            _ajudaTurmas.Text = "A turma não se muda ao editar. Para outra turma, cria um trabalho novo.";
            _perguntas.Clear();
            _perguntas.AddRange(t.Perguntas);
            _comPerguntas.IsToggled = t.Perguntas.Count > 0;
            _perguntasArea.IsVisible = _comPerguntas.IsToggled;
            MostrarPerguntas();
        }

        private void MostrarPerguntas()
        {
            _perguntasLista.Clear();
            if (_perguntas.Count == 0)
                _perguntasLista.Add(Ui.Discreto("Ainda sem perguntas. Preenche a pergunta abaixo e adiciona-a."));
            for (var i = 0; i < _perguntas.Count; i++)
            {
                var p = _perguntas[i];
                var indice = i;
                var remover = new Button { Text = "✕", FontSize = 14, Padding = new Thickness(10, 2), MinimumHeightRequest = 34, StyleClass = new[] { "Contorno" } };
                remover.Clicked += (_, _) => { _perguntas.RemoveAt(indice); MostrarPerguntas(); };
                _perguntasLista.Add(Ui.Cartao(Ui.Linha(
                    new VerticalStackLayout { Spacing = 2, Children = { Ui.Discreto($"Pergunta {i + 1} · {p.Tema}"), Ui.Texto(p.Enunciado), Ui.Discreto($"Certa: {p.Opcoes[p.Correta]}") } },
                    remover)));
            }
        }

        private async Task AdicionarPerguntaAsync()
        {
            var opcoes = _opcoes.Select(o => o.Text?.Trim() ?? string.Empty).ToArray();
            string? erro = string.IsNullOrWhiteSpace(_tema.Text) ? "Escreve o tema (serve para as estatísticas)."
                : string.IsNullOrWhiteSpace(_enunciado.Text) ? "Escreve a pergunta."
                : opcoes.Any(string.IsNullOrEmpty) ? "Preenche as 4 opções."
                : opcoes.Distinct().Count() < 4 ? "As opções têm de ser diferentes."
                : null;
            if (erro is not null) { await DisplayAlertAsync("Falta informação", erro, "OK"); return; }

            _perguntas.Add(new Pergunta(_tema.Text!.Trim(), _enunciado.Text!.Trim(), opcoes, _correta.SelectedIndex,
                string.IsNullOrWhiteSpace(_explicacao.Text) ? $"A resposta certa é \"{opcoes[_correta.SelectedIndex]}\"." : _explicacao.Text.Trim()));

            // mantém o tema para a próxima pergunta, limpa o resto
            _enunciado.Text = _explicacao.Text = string.Empty;
            foreach (var o in _opcoes) o.Text = string.Empty;
            _correta.SelectedIndex = 0;
            MostrarPerguntas();
        }

        private async Task PublicarAsync()
        {
            var escolhidas = _turmas.Where((t, i) => _turmasMarcadas[i].IsChecked)
                .Select(t => (Turma: t, Disciplina: t.Disciplinas.FirstOrDefault(d => d.Professor == EscolaService.NomeDocente)?.Nome))
                .Where(x => x.Disciplina is not null)
                .ToList();
            string? erro = string.IsNullOrWhiteSpace(_titulo.Text) ? "Escreve o título."
                : escolhidas.Count == 0 ? "Marca pelo menos uma turma onde dás aulas."
                : _comPerguntas.IsToggled && _perguntas.Count == 0 ? "Adiciona pelo menos uma pergunta, ou desliga \"Fazer na app\"."
                : null;
            if (erro is not null) { await DisplayAlertAsync("Falta informação", erro, "OK"); return; }

            var entrega = _data.Date!.Value.Date + _hora.Time!.Value;
            var titulo = _titulo.Text!.Trim();
            var descricao = string.IsNullOrWhiteSpace(_descricao.Text) ? "Sem descrição." : _descricao.Text.Trim();
            var perguntas = _comPerguntas.IsToggled ? _perguntas.ToList() : new List<Pergunta>();
            var resumo = _comPerguntas.IsToggled ? $"{_perguntas.Count} perguntas, corrigido pela app" : "entregue fora da app";

            if (_aEditar is { } atual)
            {
                if (!await DisplayAlertAsync("Guardar alterações", $"\"{titulo}\"\nEntrega: {entrega:dd/MM HH:mm}\n{resumo}\n\nAs respostas já entregues mantêm-se.", "Guardar", "Rever"))
                    return;
                atual.Titulo = titulo;
                atual.Descricao = descricao;
                atual.Entrega = entrega;
                atual.Perguntas = perguntas;
                ProfessorService.Atualizar(atual);
                await DisplayAlertAsync("Guardado", "Os alunos já veem a versão nova.", "OK");
                await Shell.Current.GoToAsync("..");
                return;
            }

            var nomes = string.Join(", ", escolhidas.Select(x => x.Turma.Nome));
            if (!await DisplayAlertAsync("Publicar trabalho", $"\"{titulo}\" para {(escolhidas.Count == 1 ? "a" : "as")} {nomes}\nEntrega: {entrega:dd/MM HH:mm}\n{resumo}", "Publicar", "Rever"))
                return;

            foreach (var (turma, disciplina) in escolhidas)
                ProfessorService.Criar(new TrabalhoCriado
                {
                    TurmaId = turma.Id,
                    Disciplina = disciplina!,
                    Titulo = titulo,
                    Descricao = descricao,
                    Entrega = entrega,
                    Perguntas = perguntas.ToList()
                });
            await DisplayAlertAsync("Publicado", escolhidas.Count == 1 ? "Os alunos já podem ver o trabalho." : $"Publicado em {escolhidas.Count} turmas.", "OK");
            await Shell.Current.GoToAsync("..");
        }
    }
}
