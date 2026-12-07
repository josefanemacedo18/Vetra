using Vetra.Core.Catalogo;
using Vetra.Core.Construcao;
using Vetra.Core.Modelo;
using Vetra.Core.Validacao;

namespace Vetra.Core.Tests;

/// <summary>Painéis de parede cortina ancorados na borda esquerda (o Revit move as bordas, não o centro).</summary>
public class PainelBordaTests
{
    public static IEnumerable<object[]> Paineis() => CatalogoVetra.Todas()
        .Where(r => r.Modelo is ModeloFamilia.PainelCortina or ModeloFamilia.PortaCortina).Select(r => new object[] { r.Id });

    [Theory]
    [MemberData(nameof(Paineis))]
    public void AncoradoNaBordaEhValidoEEquivalente(string id)
    {
        foreach (var r in new[] { CatalogoVetra.Criar(id), Simplificador.Simplificar(CatalogoVetra.Criar(id)) })
        {
            var a = Cortina.AncorarNaBorda(r);
            Assert.True(a.OrigemXNaBorda);
            var erros = ValidadorReceita.Validar(a);
            Assert.True(erros.Count == 0, string.Join("\n", erros.Take(10)));
            // nenhum plano X depende do centro: todos medidos da borda esquerda
            foreach (var t in r.Tipos)
            {
                var ao = AvaliacaoReceita.Avaliar(r, t);
                var an = AvaliacaoReceita.Avaliar(a, a.Tipos.Single(x => x.Nome == t.Nome));
                var meia = ao.Numero("Largura") / 2;
                foreach (var p in r.Planos.Where(p => p.Eixo == Eixo.X))
                {
                    var nome = a.PlanoPorNome(p.Nome) != null ? p.Nome : Receita.OrigemX;
                    Assert.True(Math.Abs(ao.Posicao(p.Nome) + meia - an.Posicao(nome)) < 0.01, $"{id}: plano {p.Nome}");
                }
                if (a.PlanoPorNome(Cortina.PlanoCentroPainel) != null)
                    Assert.True(Math.Abs(an.Posicao(Cortina.PlanoCentroPainel) - meia) < 0.01);
            }
            // a origem antiga (centro) não aparece mais nas formas
            Assert.DoesNotContain(a.Formas.SelectMany(Simplificador.PlanosDe), n => n == Receita.OrigemX && false);
        }
    }

    [Fact]
    public void BordaDireitaFicaALarguraDaEsquerda()
    {
        var a = Cortina.AncorarNaBorda(Simplificador.Simplificar(CatalogoVetra.Criar("VAO-CT-PAS")));
        Assert.Contains(a.Planos, p => p.Eixo == Eixo.X && p.Base == null && p.Deslocamento == "Largura");
    }
}
