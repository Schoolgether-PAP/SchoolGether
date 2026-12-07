using schoolgether.Models;
using schoolgether.Services;

namespace schoolgether.Pages
{
    public partial class CalendarioPage : ContentPage
    {
        private DateTime _mes = new(DateTime.Today.Year, DateTime.Today.Month, 1);
        private DateTime _dia = DateTime.Today;
        private readonly Button _propor = new() { Text = "🗓️ Propor evento à direção", StyleClass = new[] { "Contorno" } };

        public CalendarioPage()
        {
            InitializeComponent();

            var nomes = new[] { "S", "T", "Q", "Q", "S", "S", "D" };
            for (var i = 0; i < 7; i++)
                SemanaGrid.Add(new Label { Text = nomes[i], HorizontalOptions = LayoutOptions.Center, FontFamily = "OpenSansSemibold", FontSize = 13, Style = (Style)Application.Current!.Resources["Muted"] }, i, 0);

            // o docente propõe eventos; a direção aprova (e só então aparecem a todos)
            _propor.Clicked += async (_, _) => await Shell.Current.GoToAsync("ProporEvento");
            Raiz.Insert(1, _propor);
        }

        protected override void OnAppearing()
        {
            base.OnAppearing();
            Header.Atualizar();

            var papel = SessionService.Current?.Role;
            _propor.IsVisible = papel is "docente" or "instituicao";
            var minhas = ProfessorService.Propostas.Count(p => p.Autor == EscolaService.NomeDocenteAtual && p.Estado == EstadoProposta.Pendente);
            _propor.Text = papel == "instituicao" ? "📅 Criar evento"
                : minhas > 0 ? $"🗓️ Propor evento · {minhas} à espera" : "🗓️ Propor evento à direção";
            Desenhar();
            _ = Animacoes.EntrarAsync(Raiz);
        }

        private static bool Mesmo(DateTime a, DateTime b) => a.Date == b.Date;

        private Color Cor(string claro, string escuro) =>
            (Color)Application.Current!.Resources[Application.Current.RequestedTheme == AppTheme.Dark ? escuro : claro];

        private void Desenhar()
        {
            MesLabel.Text = _mes.ToString("MMMM yyyy", EscolaService.Pt);

            var doMes = Todos().Where(e => e.Inicio.Year == _mes.Year && e.Inicio.Month == _mes.Month).OrderBy(e => e.Inicio).ToList();

            // grelha: começa à segunda-feira
            DiasGrid.Children.Clear();
            DiasGrid.RowDefinitions.Clear();
            var desvio = ((int)_mes.DayOfWeek + 6) % 7;
            var dias = DateTime.DaysInMonth(_mes.Year, _mes.Month);
            var linhas = (int)Math.Ceiling((desvio + dias) / 7.0);
            for (var r = 0; r < linhas; r++)
                DiasGrid.RowDefinitions.Add(new RowDefinition(44));

            for (var d = 1; d <= dias; d++)
            {
                var data = new DateTime(_mes.Year, _mes.Month, d);
                var pos = desvio + d - 1;
                var selecionado = Mesmo(data, _dia);
                var hoje = Mesmo(data, DateTime.Today);
                var temEventos = doMes.Any(e => Mesmo(e.Inicio, data));

                var numero = new Label
                {
                    Text = d.ToString(),
                    FontSize = 15,
                    FontFamily = selecionado || hoje ? "OpenSansSemibold" : "OpenSansRegular",
                    HorizontalOptions = LayoutOptions.Center,
                    TextColor = selecionado ? Cor("White", "PrimaryDarkText") : Cor("TextLight", "TextDark")
                };
                var ponto = new Microsoft.Maui.Controls.Shapes.Ellipse
                {
                    WidthRequest = 6, HeightRequest = 6, HorizontalOptions = LayoutOptions.Center,
                    Fill = selecionado ? Cor("White", "PrimaryDarkText") : Cor("Accent", "PrimaryDark"),
                    IsVisible = temEventos
                };

                var celula = new Border
                {
                    Padding = new Thickness(0, 4),
                    StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 22 },
                    StrokeThickness = hoje && !selecionado ? 2 : 0,
                    Stroke = Cor("Primary", "PrimaryDark"),
                    BackgroundColor = selecionado ? Cor("Primary", "PrimaryDark") : Colors.Transparent,
                    Content = new VerticalStackLayout { Spacing = 2, VerticalOptions = LayoutOptions.Center, Children = { numero, ponto } }
                };
                SemanticProperties.SetDescription(celula, $"{data.ToString("d 'de' MMMM", EscolaService.Pt)}{(temEventos ? ", tem eventos" : string.Empty)}");
                celula.GestureRecognizers.Add(new TapGestureRecognizer { Command = new Command(() => { _dia = data; Desenhar(); }) });
                DiasGrid.Add(celula, pos % 7, pos / 7);
            }

            DiaLabel.Text = Mesmo(_dia, DateTime.Today)
                ? $"Hoje, {_dia.ToString("d 'de' MMMM", EscolaService.Pt)}"
                : _dia.ToString("dddd, d 'de' MMMM", EscolaService.Pt);

            var doDia = doMes.Where(e => Mesmo(e.Inicio, _dia)).Select(Item).ToList();
            BindableLayout.SetItemsSource(EventosLista, doDia);
            VazioLabel.IsVisible = doDia.Count == 0;

            var outros = doMes.Where(e => !Mesmo(e.Inicio, _dia)).Select(Item).ToList();
            BindableLayout.SetItemsSource(ProximosLista, outros);
            ProximosTitulo.IsVisible = outros.Count > 0;
        }

        /// <summary>Eventos da escola mais os prazos dos trabalhos (do aluno, ou das turmas do docente). Os prazos têm id negativo.</summary>
        private static Evento[] Todos()
        {
            var conta = SessionService.Current;
            var trabalhos = conta?.Role switch
            {
                "aluno" => EscolaService.TrabalhosDoAluno.ToList(),
                "docente" => ProfessorService.TrabalhosDoDocente(),
                _ => new List<EscolaService.Trabalho>()
            };
            var entregues = conta?.Role == "aluno" ? EscolaService.Entregues : new HashSet<int>();
            var prazos = trabalhos.Where(t => t.Entrega is not null).Select(t => new Evento(-t.Id, t.Entrega!.Value, t.Entrega.Value,
                $"📝 {t.Titulo}", conta?.Role == "docente" ? $"{t.Disciplina} · turma {t.TurmaId}" : t.Disciplina,
                entregues.Contains(t.Id) ? "Já entregaste este trabalho. ✅" : t.Descricao, true));
            return EscolaService.Eventos.Concat(prazos).ToArray();
        }

        private static EventoItem Item(Evento e) => e.Id < 0
            ? new(e.Id, e.Inicio.ToString("dd/MM"), $"entrega até {e.Inicio:HH:mm}", e.Titulo,
                $"{e.Local} · {(SessionService.Current?.Role == "aluno" && EscolaService.Entregues.Contains(-e.Id) ? "Entregue ✅" : e.Fim < DateTime.Now ? "Prazo terminado" : "Prazo de entrega")}")
            : new(e.Id, e.Inicio.ToString("dd/MM"), EscolaService.Horas(e), e.Titulo,
                $"{e.Local} · {(e.Fim < DateTime.Now ? "Terminado" : "Publicado")}");

        private void MudarMes(int meses)
        {
            _mes = _mes.AddMonths(meses);
            var primeiro = Todos().Where(e => e.Inicio.Year == _mes.Year && e.Inicio.Month == _mes.Month).OrderBy(e => e.Inicio).FirstOrDefault();
            _dia = _mes.Year == DateTime.Today.Year && _mes.Month == DateTime.Today.Month ? DateTime.Today : primeiro?.Inicio.Date ?? _mes;
            Desenhar();
        }

        private void OnAnteriorClicked(object? sender, EventArgs e) => MudarMes(-1);

        private void OnSeguinteClicked(object? sender, EventArgs e) => MudarMes(1);

        private void OnProximoTapped(object? sender, TappedEventArgs e)
        {
            if ((sender as BindableObject)?.BindingContext is EventoItem item && Todos().FirstOrDefault(x => x.Id == item.Id) is { } ev)
            {
                _dia = ev.Inicio.Date;
                Desenhar();
            }
        }

        private async void OnEventoTapped(object? sender, TappedEventArgs e)
        {
            if (sender is VisualElement toque) await Animacoes.ToqueAsync(toque);
            if ((sender as BindableObject)?.BindingContext is not EventoItem item
                || Todos().FirstOrDefault(x => x.Id == item.Id) is not { } evento)
                return;

            if (evento.Id < 0)
            {
                var aluno = SessionService.Current?.Role == "aluno";
                if (await DisplayAlertAsync(evento.Titulo, $"{evento.Local}\nEntrega até {evento.Inicio.ToString("dddd, d 'de' MMMM 'às' HH:mm", EscolaService.Pt)}\n\n{evento.Descricao}", "Abrir trabalho", "Fechar"))
                    await Shell.Current.GoToAsync(aluno ? "Trabalhos" : $"ProfTrabalho?id={-evento.Id}");
                return;
            }

            var quando = evento.Inicio.ToString("dddd, d 'de' MMMM", EscolaService.Pt);
            await DisplayAlertAsync(evento.Titulo, $"{quando}\n{EscolaService.Horas(evento)} · {evento.Local}\n\n{evento.Descricao}", "Fechar");
        }
    }
}
