using schoolgether.Services;

namespace schoolgether.Tests;

/// <summary>Testes às regras de cálculo da app (médias, prazos, risco, lembretes, chaves por conta e CSV).</summary>
public class RegrasTests
{
    private static readonly DateTime Agora = new(2026, 12, 3, 14, 0, 0);

    // ---- médias e notas ----

    [Fact]
    public void Media_SemValores_EhNula() => Assert.Null(Regras.Media([]));

    [Theory]
    [InlineData(new[] { 15.5, 17, 13, 14.5, 12.5 }, 14.5)]
    [InlineData(new[] { 10.0, 11 }, 10.5)]
    [InlineData(new[] { 14.25, 14.0 }, 14.1)]   // 14,125 → 14,1
    [InlineData(new[] { 14.15, 14.15 }, 14.2)]  // 0,05 arredonda para cima
    public void Media_ArredondaAUmaCasa(double[] notas, double esperado) => Assert.Equal(esperado, Regras.Media(notas));

    [Theory]
    [InlineData(14.5, "14,5")]
    [InlineData(15.0, "15")]
    [InlineData(9.46, "9,5")]
    public void Formatar_UsaVirgulaPortuguesa(double valor, string esperado) => Assert.Equal(esperado, Regras.Formatar(valor));

    // ---- alunos em risco ----

    [Theory]
    [InlineData(9.4, 0, true)]     // média negativa
    [InlineData(9.5, 0, false)]    // 9,5 já é positiva
    [InlineData(16.0, 2, true)]    // dois trabalhos em falta
    [InlineData(16.0, 1, false)]
    [InlineData(null, 0, false)]   // sem notas e sem faltas: ainda não há razão para alarme
    [InlineData(null, 3, true)]
    public void EmRisco_MediaNegativaOuDuasFaltas(double? media, int emFalta, bool esperado) =>
        Assert.Equal(esperado, Regras.EmRisco(media, emFalta));

    // ---- prazos ----

    [Fact]
    public void Prazo_SemData() => Assert.Equal(("Sem data", false), Regras.Prazo(null, Agora));

    [Fact]
    public void Prazo_Hoje_EhUrgente() => Assert.Equal(("hoje", true), Regras.Prazo(Agora.AddHours(5), Agora));

    [Fact]
    public void Prazo_Amanha_EhUrgente() => Assert.Equal(("amanhã", true), Regras.Prazo(Agora.AddDays(1), Agora));

    [Fact]
    public void Prazo_DoisDias_UrgenteSoSeFaltarMenosDe48h()
    {
        Assert.Equal(("em 2 dias", true), Regras.Prazo(new DateTime(2026, 12, 5, 9, 0, 0), Agora));    // faltam 43 h
        Assert.Equal(("em 2 dias", false), Regras.Prazo(new DateTime(2026, 12, 5, 23, 59, 0), Agora)); // faltam 58 h
    }

    [Fact]
    public void Prazo_Atrasado()
    {
        Assert.Equal(("atrasado hoje", true), Regras.Prazo(Agora.AddHours(-2), Agora));
        Assert.Equal(("atrasado há 1 dia", true), Regras.Prazo(Agora.AddDays(-1), Agora));
        Assert.Equal(("atrasado há 6 dias", true), Regras.Prazo(new DateTime(2026, 11, 27, 23, 59, 0), Agora));
    }

    // ---- tempo relativo ----

    [Theory]
    [InlineData(0, "agora mesmo")]
    [InlineData(5, "há 5 min")]
    [InlineData(90, "há 1 h")]
    [InlineData(60 * 23, "há 23 h")]
    public void QuandoTexto_MinutosEHoras(int minutosAtras, string esperado) =>
        Assert.Equal(esperado, Regras.QuandoTexto(Agora.AddMinutes(-minutosAtras), Agora));

    [Fact]
    public void QuandoTexto_DiasEData()
    {
        Assert.Equal("ontem", Regras.QuandoTexto(Agora.AddHours(-26), Agora));
        Assert.Equal("há 4 dias", Regras.QuandoTexto(Agora.AddDays(-4), Agora));
        Assert.Equal("01/10/2026", Regras.QuandoTexto(new DateTime(2026, 10, 1), Agora));
    }

    // ---- lembretes ----

    [Fact]
    public void Lembrete_24HorasAntes() =>
        Assert.Equal(new DateTime(2026, 12, 14, 23, 59, 0), Regras.Lembrete(new DateTime(2026, 12, 15, 23, 59, 0), Agora));

    [Fact]
    public void Lembrete_DuasHorasAntesSeJaFaltarMenosDeUmDia() =>
        Assert.Equal(Agora.AddHours(8), Regras.Lembrete(Agora.AddHours(10), Agora));

    [Fact]
    public void Lembrete_NuloSeJaNaoFazSentido()
    {
        Assert.Null(Regras.Lembrete(null, Agora));
        Assert.Null(Regras.Lembrete(Agora.AddHours(-1), Agora));   // já passou
        Assert.Null(Regras.Lembrete(Agora.AddHours(1), Agora));    // falta menos de 2 h
    }

    // ---- chaves por conta (privacidade) ----

    [Fact]
    public void ChaveConta_NaoTemOEmailEIgnoraMaiusculasEEspacos()
    {
        var a = Regras.ChaveConta("submissoes", "Ana.Silva@Escola.pt");
        var b = Regras.ChaveConta("submissoes", "  ana.silva@escola.pt ");
        Assert.Equal(a, b);
        Assert.StartsWith("submissoes_", a);
        Assert.Equal("submissoes_".Length + 12, a.Length);
        Assert.DoesNotContain("ana", a, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void ChaveConta_ContasDiferentesTemChavesDiferentes() =>
        Assert.NotEqual(Regras.ChaveConta("x", "a@escola.pt"), Regras.ChaveConta("x", "b@escola.pt"));

    // ---- CSV ----

    [Theory]
    [InlineData("Ana", "Ana")]
    [InlineData("Silva; Ana", "\"Silva; Ana\"")]
    [InlineData("O \"melhor\"", "\"O \"\"melhor\"\"\"")]
    [InlineData("duas\nlinhas", "\"duas\nlinhas\"")]
    [InlineData(null, "")]
    public void CampoCsv_EscapaOQueEPreciso(string? campo, string esperado) => Assert.Equal(esperado, Regras.CampoCsv(campo));

    [Fact]
    public void Csv_JuntaComPontoEVirgulaECrlf() =>
        Assert.Equal("Aluno;Média\r\nAna;14,5", Regras.Csv([["Aluno", "Média"], ["Ana", "14,5"]]));

    // ---- percentagens ----

    [Theory]
    [InlineData(0, 0, 0)]
    [InlineData(1, 3, 33)]
    [InlineData(2, 3, 67)]
    [InlineData(1, 8, 13)]   // 12,5 → 13
    [InlineData(5, 5, 100)]
    public void Percentagem_Arredonda(int parte, int total, int esperado) => Assert.Equal(esperado, Regras.Percentagem(parte, total));

    // ---- chat ----

    [Theory]
    [InlineData("2026-12-03", "Hoje")]
    [InlineData("2026-12-02", "Ontem")]
    [InlineData("2026-11-20", "20 de novembro")]
    [InlineData("2025-12-03", "03/12/2025")]
    public void DiaTexto_SeparaPorDia(string dia, string esperado) => Assert.Equal(esperado, Regras.DiaTexto(DateTime.Parse(dia), Agora));

    [Fact]
    public void PorLer_IgnoraAsMinhasEAsJaVistas()
    {
        var mensagens = new[] { (Agora.AddMinutes(-5), false), (Agora.AddMinutes(1), true), (Agora.AddMinutes(2), false), (Agora.AddMinutes(3), false) };
        Assert.Equal(2, Regras.PorLer(mensagens, Agora));
        Assert.Equal(0, Regras.PorLer(mensagens, Agora.AddHours(1)));
    }
}
