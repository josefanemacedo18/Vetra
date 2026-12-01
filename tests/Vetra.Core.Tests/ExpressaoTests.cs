using Vetra.Core.Expressoes;

namespace Vetra.Core.Tests;

public class ExpressaoTests
{
    private static Valor Comp(double v) => new(v, Unidade.Distancia);

    private static Valor Resolver(string nome) => nome switch
    {
        "Largura" => Comp(1000),
        "Altura" => Comp(2100),
        "Batente" => Comp(40),
        "Folhas" => new Valor(2, Unidade.Numero),
        "Bandeira" => new Valor(1, Unidade.Booleano),
        "Angulo" => new Valor(30, Unidade.Ang),
        _ => throw new ErroExpressao(nome),
    };

    [Theory]
    [InlineData("Largura / 2", 500)]
    [InlineData("-Largura / 2 + Batente", -460)]
    [InlineData("(Largura - 2 * Batente) / Folhas", 460)]
    [InlineData("if(Bandeira, Altura - 10 * Batente, Altura)", 1700)]
    [InlineData("sqrt(Largura ^ 2 + Altura ^ 2)", 2325.94)]
    [InlineData("Largura * sin(Angulo)", 500)]
    public void AvaliaComprimentos(string f, double esperado)
    {
        var v = Expressao.Avaliar(f, Resolver);
        Assert.Equal(Unidade.Distancia, v.U);
        Assert.Equal(esperado, v.V, 2);
    }

    [Theory]
    [InlineData("Largura + Folhas")]
    [InlineData("if(Bandeira, Altura, 0)")]
    [InlineData("sqrt(Largura)")]
    [InlineData("Largura > Folhas")]
    public void RejeitaUnidadesIncompativeis(string f) =>
        Assert.Throws<ErroExpressao>(() => Expressao.Avaliar(f, Resolver));

    [Theory]
    [InlineData("(-Largura / 2 + Batente) - (-Largura / 2)", "Batente")]
    [InlineData("(Largura / 2) - (-(Largura / 2))", "Largura")]
    [InlineData("0 + Batente * 1", "Batente")]
    [InlineData("Largura * 3 / 4 - Largura / 4", "Largura / 2")]
    public void CanonizaCombinacoesLineares(string f, string esperado) =>
        Assert.Equal(esperado, Expressao.Canonica(f));

    [Fact]
    public void NaoImprimeMenosUnarioAposOperador()
    {
        var c = Expressao.Canonica("Largura * (-sqrt(3) / 2)");
        Assert.DoesNotContain("* -", c);
        Assert.Equal(-866.03, Expressao.Avaliar(c, Resolver).V, 2);
    }

    [Fact]
    public void DetectaProblemasDeCompatibilidadeComRevit()
    {
        Assert.NotEmpty(Expressao.ProblemasRevit(Expressao.Analisar("Largura * 0.5")));
        Assert.NotEmpty(Expressao.ProblemasRevit(Expressao.Analisar("max(Largura, Altura)")));
        Assert.Empty(Expressao.ProblemasRevit(Expressao.Analisar("if(and(Bandeira, not(Folhas = 1)), Largura, Altura)")));
    }

    [Fact]
    public void SubstituiNomesInteiros()
    {
        var mapa = new Dictionary<string, string> { ["Largura"] = "Width", ["Altura"] = "Height" };
        Assert.Equal("Width / 2 + Largura_Batente - Height", Expressao.SubstituirNomes("Largura / 2 + Largura_Batente - Altura", mapa));
    }
}
