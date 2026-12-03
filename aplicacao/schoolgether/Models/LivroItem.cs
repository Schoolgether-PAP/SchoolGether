using System.ComponentModel;

namespace schoolgether.Models
{
    public class LivroItem : INotifyPropertyChanged
    {
        private static readonly Color[] CoresCapa =
        {
            Color.FromArgb("#503465"),
            Color.FromArgb("#9475B5"),
            Color.FromArgb("#63903B"),
            Color.FromArgb("#7A5A9C")
        };

        private bool _naEstante;

        public LivroItem(Livro livro, bool naEstante)
        {
            Livro = livro;
            _naEstante = naEstante;
        }

        public event PropertyChangedEventHandler? PropertyChanged;

        public Livro Livro { get; }

        public int Id => Livro.Id;

        public string Titulo => Livro.Titulo;

        public string Autor => Livro.Autor;

        public string Detalhes => $"{Livro.UnidadeCurricular} · {Livro.Licenca}";

        public string Iniciais
        {
            get
            {
                var letras = Titulo
                    .Split(' ', StringSplitOptions.RemoveEmptyEntries)
                    .Where(parte => parte.Length > 2)
                    .Take(2)
                    .Select(parte => char.ToUpperInvariant(parte[0]));

                var iniciais = string.Concat(letras);
                return iniciais.Length > 0 ? iniciais : Titulo[..1].ToUpperInvariant();
            }
        }

        public Color CorCapa => CoresCapa[Livro.Id % CoresCapa.Length];

        public ImageSource? Capa =>
            Livro.CaminhoCapa is { Length: > 0 } caminho && File.Exists(caminho)
                ? ImageSource.FromFile(caminho)
                : null;

        public bool TemCapa => Capa is not null;

        public bool SemCapa => !TemCapa;

        public bool NaEstante
        {
            get => _naEstante;
            set
            {
                if (_naEstante == value)
                    return;

                _naEstante = value;
                OnPropertyChanged(nameof(NaEstante));
                OnPropertyChanged(nameof(TextoBotao));
                OnPropertyChanged(nameof(DescricaoBotao));
            }
        }

        public Services.Manual? Manual => Services.ManuaisService.Para(Titulo);

        public bool TemManual => Manual is not null;

        public string Leitura => Manual is { } m
            ? (Services.ManuaisService.Progresso(m) is var p && p > 0 ? $"📖 {m.TotalPaginas} páginas · {p:P0} lido" : $"📖 {m.TotalPaginas} páginas · toca para ler")
            : "📄 Material do docente";

        public string TextoBotao => NaEstante ? "✓ Na estante" : "Adicionar à estante";

        public string DescricaoBotao => NaEstante
            ? $"Remover da estante: {Titulo}"
            : $"Adicionar à estante: {Titulo}";

        private void OnPropertyChanged(string nome) =>
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nome));
    }
}
