using schoolgether.Controls;
using schoolgether.Models;
using schoolgether.Services;

namespace schoolgether.Pages
{
    /// <summary>Professor: criar um trabalho, opcionalmente com perguntas de escolha múltipla corrigidas pela app.</summary>
    public class CriarTrabalhoPage : ContentPage
    {
        private readonly VerticalStackLayout _raiz = new();
        private readonly Entry _titulo = new() { Placeholder = "Ex.: Exercícios de vetores" };
        private readonly Editor _descricao = new() { Placeholder = "O que os alunos têm de fazer", AutoSize = EditorAutoSizeOption.TextChanges, MinimumHeightRequest = 80 };
        private readonly Picker _turma = new() { Title = "Turma" };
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
            _turma.ItemsSource = _turmas.Select(t => $"{t.Nome} · {t.Curso}").ToList();
            if (_turmas.Count > 0) _turma.SelectedIndex = 0;

            _raiz.Add(Ui.Titulo("Criar trabalho"));
            _raiz.Add(Ui.Discreto("Os alunos da turma veem o trabalho logo a seguir. Com perguntas, a app corrige sozinha e mostra-lhes onde melhorar."));

            _raiz.Add(Ui.Rotulo("Título"));
            _raiz.Add(Ui.Campo(_titulo));
            _raiz.Add(Ui.Rotulo("Descrição"));
            _raiz.Add(Ui.Campo(_descricao));
            _raiz.Add(Ui.Rotulo("Turma"));
            _raiz.Add(Ui.Campo(_turma));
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

            _raiz.Add(Ui.Botao("Publicar trabalho", PublicarAsync));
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
            var turma = _turma.SelectedIndex >= 0 && _turma.SelectedIndex < _turmas.Count ? _turmas[_turma.SelectedIndex] : null;
            var disciplina = turma?.Disciplinas.FirstOrDefault(d => d.Professor == EscolaService.NomeDocente)?.Nome;
            string? erro = string.IsNullOrWhiteSpace(_titulo.Text) ? "Escreve o título."
                : turma is null || disciplina is null ? "Escolhe uma turma onde dás aulas."
                : _comPerguntas.IsToggled && _perguntas.Count == 0 ? "Adiciona pelo menos uma pergunta, ou desliga \"Fazer na app\"."
                : null;
            if (erro is not null) { await DisplayAlertAsync("Falta informação", erro, "OK"); return; }

            var entrega = _data.Date!.Value.Date + _hora.Time!.Value;
            var resumo = _comPerguntas.IsToggled ? $"{_perguntas.Count} perguntas, corrigido pela app" : "entregue fora da app";
            if (!await DisplayAlertAsync("Publicar trabalho", $"\"{_titulo.Text!.Trim()}\" para a turma {turma!.Nome}\nEntrega: {entrega:dd/MM HH:mm}\n{resumo}", "Publicar", "Rever"))
                return;

            ProfessorService.Criar(new TrabalhoCriado
            {
                TurmaId = turma.Id,
                Disciplina = disciplina!,
                Titulo = _titulo.Text.Trim(),
                Descricao = string.IsNullOrWhiteSpace(_descricao.Text) ? "Sem descrição." : _descricao.Text.Trim(),
                Entrega = entrega,
                Perguntas = _comPerguntas.IsToggled ? _perguntas.ToList() : new()
            });
            await DisplayAlertAsync("Publicado", "Os alunos já podem ver o trabalho.", "OK");
            await Shell.Current.GoToAsync("..");
        }
    }
}
