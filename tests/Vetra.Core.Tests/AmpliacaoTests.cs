using Vetra.Core.Catalogo;
using Vetra.Core.Modelo;
using Vetra.Core.Visualizacao;

namespace Vetra.Core.Tests;

public class AmpliacaoTests
{
    private static readonly List<Receita> Todas = CatalogoVetra.Todas().ToList();

    [Fact]
    public void CatalogoTemTodasAsCategoriasDaVersao11()
    {
        Assert.True(Todas.Count >= 191, $"Catálogo com {Todas.Count} famílias.");
        var porGrupo = Todas.GroupBy(CatalogoVetra.CategoriaDoCatalogo).ToDictionary(g => g.Key, g => g.Count());
        Assert.True(porGrupo[CategoriaVetra.Vao] >= 15);
        Assert.True(porGrupo[CategoriaVetra.Cortina] >= 18);
    }

    [Fact]
    public void TodaReceitaTemMovimentoEFolhasCoerentes()
    {
        foreach (var r in Todas)
        {
            Assert.False(string.IsNullOrWhiteSpace(r.Movimento), r.Id);
            if (r.Movimento is "Fixa" or "Vão (sem folha)") continue;
            Assert.True(r.Folhas >= 1, $"{r.Id} sem número de folhas.");
        }
    }

    [Fact]
    public void TodoParametroTemTraducaoUnica()
    {
        var nomes = Todas.SelectMany(r => r.Parametros).Select(p => p.Nome).Distinct().ToList();
        var faltando = nomes.Where(n => !n.StartsWith("Vetra_") && !Traducao.Ingles.ContainsKey(n)).ToList();
        Assert.True(faltando.Count == 0, "Sem tradução: " + string.Join(", ", faltando));
        var repetidos = Traducao.Ingles.GroupBy(kv => kv.Value).Where(g => g.Count() > 1).Select(g => g.Key).ToList();
        Assert.True(repetidos.Count == 0, "Traduções repetidas: " + string.Join(", ", repetidos));
    }

    /// <summary>Parâmetros compartilhados exigem o mesmo tipo de dado para o mesmo nome em todas as famílias.</summary>
    [Fact]
    public void MesmoNomeTemSempreOMesmoTipo()
    {
        var conflitos = Todas.SelectMany(r => r.Parametros).GroupBy(p => p.Nome).Where(g => g.Select(p => p.Tipo).Distinct().Count() > 1).Select(g => g.Key).ToList();
        Assert.True(conflitos.Count == 0, "Conflitos: " + string.Join(", ", conflitos));
    }

    [Fact]
    public void TodaReceitaTemDadosBim()
    {
        foreach (var r in Todas)
        {
            foreach (var p in new[] { "Classificacao_OmniClass", "Classificacao_NBR15965", "Codigo_Uniformat", "Tipo_Abertura", "Numero_Folhas" })
                Assert.True(r.Parametro(p) != null, $"{r.Id} sem {p}");
        }
        Assert.Equal("B2030", CatalogoVetra.Criar("POR-PTA-COR").Parametro("Codigo_Uniformat")!.PadraoTexto);
        Assert.Equal("C1020", CatalogoVetra.Criar("POR-GIR-1").Parametro("Codigo_Uniformat")!.PadraoTexto);
    }

    [Fact]
    public void MiniaturasSaoGeradasParaTodas()
    {
        foreach (var r in Todas)
        {
            var d = Miniatura.Gerar(r);
            Assert.True(d.Elevacao.Poligonos.Count > 0, $"{r.Id}: elevação vazia");
            Assert.True(d.Planta.Poligonos.Count + d.Planta.Linhas.Count > 0, $"{r.Id}: planta vazia");
            var pts = d.Elevacao.Poligonos.Concat(d.Planta.Poligonos).SelectMany(p => p.Aneis.SelectMany(a => a));
            Assert.All(pts, p => Assert.True(double.IsFinite(p.X) && double.IsFinite(p.Y), r.Id));
            Assert.StartsWith("<svg", Miniatura.Svg(r));
        }
    }

    [Fact]
    public void CopiaDoCatalogoEIndependente()
    {
        var a = CatalogoVetra.Criar("JAN-COR-2");
        a.Parametro("Largura")!.Padrao = 3333;
        a.Tipos.Clear();
        var b = CatalogoVetra.Criar("JAN-COR-2");
        Assert.NotEqual(3333, b.Parametro("Largura")!.Padrao);
        Assert.NotEmpty(b.Tipos);
    }

    [Fact]
    public void FacetasPermitemFiltrar()
    {
        var itens = CatalogoVetra.Itens;
        Assert.Contains(itens, i => i.Facetas.Movimento == "Correr" && i.Categoria == CategoriaVetra.Porta);
        Assert.Contains(itens, i => i.Facetas.Recursos.Contains("Corta-fogo"));
        Assert.Contains(itens, i => i.Facetas.TextoBusca.Contains("bay window"));
        Assert.All(itens.Where(i => i.Facetas.LarguraMax > 0), i => Assert.True(i.Facetas.LarguraMin <= i.Facetas.LarguraMax));
    }

    [Fact]
    public void PlantaDePortaEhCorteEmUmMetroEVinte()
    {
        var r = CatalogoVetra.Criar("POR-GIR-1");
        var a = AvaliacaoReceita.Avaliar(r);
        Assert.Equal(1200, Miniatura.AlturaDeCorte(r, a));
        Assert.Null(Miniatura.AlturaDeCorte(CatalogoVetra.Criar("CLA-FIX"), AvaliacaoReceita.Avaliar(CatalogoVetra.Criar("CLA-FIX"))));
    }
}
