using System.Text.RegularExpressions;
using Vetra.Core.Catalogo;
using Vetra.Core.Especificacao;
using Vetra.Core.Modelo;
using Vetra.Core.Validacao;

namespace Vetra.Core.Tests;

public class CatalogoTests
{
    public static IEnumerable<object[]> Ids() => CatalogoVetra.Itens.Select(i => new object[] { i.Id });

    [Theory]
    [MemberData(nameof(Ids))]
    public void ReceitaEhValidaEmTodosOsTipos(string id)
    {
        var r = CatalogoVetra.Criar(id);
        var erros = ValidadorReceita.Validar(r);
        Assert.True(erros.Count == 0, string.Join(Environment.NewLine, erros.Take(25)));
    }

    [Theory]
    [MemberData(nameof(Ids))]
    public void ReceitaTemGeometriaETipos(string id)
    {
        var r = CatalogoVetra.Criar(id);
        Assert.NotEmpty(r.Formas);
        Assert.NotEmpty(r.Tipos);
        Assert.StartsWith("Vetra ", r.Nome);
        Assert.All(r.Formas, f => Assert.False(string.IsNullOrWhiteSpace(f.Nome)));
    }

    [Fact]
    public void IdsSaoUnicos()
    {
        var ids = CatalogoVetra.Itens.Select(i => i.Id).ToList();
        Assert.Equal(ids.Count, ids.Distinct().Count());
        var nomes = CatalogoVetra.Itens.Select(i => i.Nome).ToList();
        Assert.Equal(nomes.Count, nomes.Distinct().Count());
    }

    [Fact]
    public void CatalogoCobreTodasAsCategorias()
    {
        foreach (var c in Enum.GetValues<CategoriaVetra>())
            Assert.Contains(CatalogoVetra.Itens, i => i.Categoria == c);
    }

    /// <summary>Cada item das seções 1 a 3 de docs/catalogo.md precisa estar atendido por alguma receita.</summary>
    [Fact]
    public void TodosOsItensDoCatalogoDocumentadoSaoCobertos()
    {
        var doc = File.ReadAllLines(Caminho("docs/catalogo.md"));
        var cobertos = new HashSet<string>(CatalogoVetra.Itens.SelectMany(i => i.Cobertura), StringComparer.OrdinalIgnoreCase);
        var faltando = new List<string>();
        var secao = 0;
        foreach (var linha in doc)
        {
            var m = Regex.Match(linha, @"^## (\d+)\.");
            if (m.Success) secao = int.Parse(m.Groups[1].Value);
            if (secao is < 1 or > 3) continue;
            string? item = null;
            var h3 = Regex.Match(linha, @"^### (.+)$");
            if (h3.Success) item = h3.Groups[1].Value.Trim();
            var bullet = Regex.Match(linha, @"^- (.+)$");
            if (bullet.Success) item = bullet.Groups[1].Value.Trim();
            if (item != null && !cobertos.Contains(item)) faltando.Add(item);
        }
        Assert.True(faltando.Count == 0, "Itens sem receita: " + string.Join(" | ", faltando.Distinct()));
    }

    [Fact]
    public void EspecificacaoFazIdaEVoltaEmJson()
    {
        var e = new EspecificacaoFamilia
        {
            ReceitaId = "POR-GIR-1",
            NomeFamilia = "Minha Porta",
            Valores = { ["Largura"] = 900, ["Tipo_Folha"] = 2 },
            Textos = { ["Material_Folha"] = "Carvalho" },
            Tipos = new() { new TipoFamilia { Nome = "P1", Valores = { ["Largura"] = 700 } } },
        };
        var r = EspecificacaoFamilia.DeJson(e.ParaJson()).Aplicar();
        Assert.Equal("Minha Porta", r.Nome);
        Assert.Equal(900, r.Parametro("Largura")!.Padrao);
        Assert.Equal("Carvalho", r.Parametro("Material_Folha")!.PadraoTexto);
        Assert.Single(r.Tipos);
        Assert.Empty(ValidadorReceita.Validar(r));
    }

    [Fact]
    public void ValidacaoDetectaTipoInvalido()
    {
        var e = new EspecificacaoFamilia
        {
            ReceitaId = "JAN-COR-2",
            Tipos = new() { new TipoFamilia { Nome = "Minúscula", Valores = { ["Largura"] = 50 } } },
        };
        var (_, erros) = e.AplicarEValidar();
        Assert.NotEmpty(erros);
    }

    [Fact]
    public void CsvDeTiposImportaComVirgulaDecimal()
    {
        var r = CatalogoVetra.Criar("JAN-COR-2");
        var tipos = CsvTipos.Importar("Nome;Largura;Altura\nJ1;1500;1200\nJ2;1800,5;1000", r);
        Assert.Equal(2, tipos.Count);
        Assert.Equal(1800.5, tipos[1].Valores["Largura"]);
        var csv = CsvTipos.Exportar(r, new[] { "Largura", "Altura" });
        Assert.StartsWith("Nome;Largura;Altura", csv);
    }

    private static string Caminho(string relativo)
    {
        var d = new DirectoryInfo(AppContext.BaseDirectory);
        while (d != null && !Directory.Exists(Path.Combine(d.FullName, "docs"))) d = d.Parent;
        return Path.Combine(d?.FullName ?? ".", relativo);
    }
}
