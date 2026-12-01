using System.Text;
using Vetra.Core.Catalogo;
using Vetra.Core.Especificacao;
using Vetra.Core.Modelo;
using Vetra.Core.Validacao;
using Vetra.Core.Visualizacao;

// Gera docs/receitas.md (índice de todas as receitas do catálogo) e exemplos de especificação.
var raiz = args.Length > 0 ? args[0] : Directory.GetCurrentDirectory();
var sb = new StringBuilder();
var receitas = CatalogoVetra.Todas().ToList();
sb.AppendLine("# Receitas do catálogo Vetra");
sb.AppendLine();
sb.AppendLine("> Arquivo gerado por `dotnet run --project tools/GerarDoc`. Não edite à mão.");
sb.AppendLine();
sb.AppendLine($"Versão do catálogo: **{CatalogoVetra.Versao}** — **{receitas.Count} famílias paramétricas**.");
sb.AppendLine();
sb.AppendLine("| Categoria | Famílias | Formas | Planos de referência | Tipos |");
sb.AppendLine("|---|---|---|---|---|");
foreach (var g in receitas.GroupBy(CatalogoVetra.CategoriaDoCatalogo))
    sb.AppendLine($"| {CatalogoVetra.NomeCategoria(g.Key)} | {g.Count()} | {g.Sum(r => r.Formas.Count)} | {g.Sum(r => r.Planos.Count)} | {g.Sum(r => r.Tipos.Count)} |");
sb.AppendLine();
sb.AppendLine("| Tipo de imóvel | Famílias indicadas |");
sb.AppendLine("|---|---|");
foreach (var u in UsosImovel.Todos)
    sb.AppendLine($"| {u} | {receitas.Count(r => r.Usos.Contains(u))} |");
sb.AppendLine();
foreach (var g in receitas.GroupBy(CatalogoVetra.CategoriaDoCatalogo))
{
    sb.AppendLine($"## {CatalogoVetra.NomeCategoria(g.Key)}");
    sb.AppendLine();
    foreach (var r in g)
    {
        var erros = ValidadorReceita.Validar(r);
        sb.AppendLine($"### {r.Nome} (`{r.Id}`)");
        sb.AppendLine();
        sb.AppendLine($"![{r.Nome}](miniaturas/{r.Id}.svg)");
        sb.AppendLine();
        sb.AppendLine($"{r.Descricao}");
        sb.AppendLine();
        sb.AppendLine($"- Grupo: {r.Grupo} · Movimento: {r.Movimento}{(r.Folhas > 0 ? $" · {r.Folhas} folha(s)" : "")} · Template: {r.Modelo} · {r.Formas.Count} formas · {r.Planos.Count} planos · {r.Simbolos.Count} símbolos 2D");
        sb.AppendLine($"- Tipos de imóvel: {string.Join(", ", r.Usos)}");
        sb.AppendLine($"- Tipos: {string.Join(", ", r.Tipos.Select(t => t.Nome))}");
        var editaveis = r.Parametros.Where(p => p.PodeEditar && p.Grupo is GrupoParametro.Dimensoes or GrupoParametro.Construcao or GrupoParametro.Visibilidade)
            .Select(p => p.Nome);
        sb.AppendLine($"- Parâmetros principais: {string.Join(", ", editaveis)}");
        if (r.Cobertura.Count > 0) sb.AppendLine($"- Atende a: {string.Join("; ", r.Cobertura.Distinct())}");
        sb.AppendLine($"- Validação: {(erros.Count == 0 ? "ok em todos os tipos" : string.Join(" / ", erros))}");
        sb.AppendLine();
    }
}
File.WriteAllText(Path.Combine(raiz, "docs", "receitas.md"), sb.ToString());

// miniaturas e galeria
var dirMin = Path.Combine(raiz, "docs", "miniaturas");
Directory.CreateDirectory(dirMin);
foreach (var f in Directory.GetFiles(dirMin, "*.svg")) File.Delete(f);
var gal = new StringBuilder();
gal.AppendLine("# Galeria do catálogo Vetra");
gal.AppendLine();
gal.AppendLine("> Gerada por `dotnet run --project tools/GerarDoc`. Elevação vista do lado interno e planta em corte (portas a 1,20 m, janelas a meia altura).");
gal.AppendLine("> Claraboias e vãos em laje: vista lateral e planta de topo. Linhas tracejadas vermelhas: recortes (vazios) e símbolos de abertura.");
gal.AppendLine();
foreach (var g in receitas.GroupBy(CatalogoVetra.CategoriaDoCatalogo))
{
    gal.AppendLine($"## {CatalogoVetra.NomeCategoria(g.Key)} ({g.Count()})");
    gal.AppendLine();
    gal.AppendLine("| | |");
    gal.AppendLine("|---|---|");
    var lista = g.ToList();
    for (var i = 0; i < lista.Count; i += 2)
    {
        string Cel(Receita r) => $"<img src=\"miniaturas/{r.Id}.svg\" width=\"420\" alt=\"{r.Nome}\"><br>**{r.Nome.Replace("Vetra ", "")}** `{r.Id}`";
        gal.AppendLine($"| {Cel(lista[i])} | {(i + 1 < lista.Count ? Cel(lista[i + 1]) : "")} |");
    }
    gal.AppendLine();
}
foreach (var r in receitas) File.WriteAllText(Path.Combine(dirMin, r.Id + ".svg"), Miniatura.Svg(r));
File.WriteAllText(Path.Combine(raiz, "docs", "galeria.md"), gal.ToString());

var exemplos = Path.Combine(raiz, "docs", "exemplos");
Directory.CreateDirectory(exemplos);
var porta = new EspecificacaoFamilia
{
    ReceitaId = "POR-GIR-1",
    NomeFamilia = "Porta Interna Visor 80",
    Valores = { ["Tipo_Folha"] = 2, ["Bandeira"] = 0 },
    Textos = { ["Material_Folha"] = "Madeira carvalho" },
    Tipos = new()
    {
        new TipoFamilia { Nome = "P1 - 0700 x 2100", Valores = { ["Largura"] = 700 } },
        new TipoFamilia { Nome = "P2 - 0800 x 2100", Valores = { ["Largura"] = 800 } },
        new TipoFamilia { Nome = "P3 - 0900 x 2100", Valores = { ["Largura"] = 900 } },
    },
};
File.WriteAllText(Path.Combine(exemplos, "porta-giro.json"), porta.ParaJson(true));
var lote = new[]
{
    new EspecificacaoFamilia { ReceitaId = "JAN-COR-2", NomeFamilia = "Janela Correr J1" },
    new EspecificacaoFamilia { ReceitaId = "JAN-MAX-1", NomeFamilia = "Janela Maxim-Ar Banheiro", Valores = { ["Peitoril"] = 1600 } },
    new EspecificacaoFamilia { ReceitaId = "CLA-MOD", NomeFamilia = "Claraboia Modular 3x2", Valores = { ["Colunas"] = 3, ["Linhas"] = 2 } },
};
File.WriteAllText(Path.Combine(exemplos, "lote.json"), "[\n" + string.Join(",\n", lote.Select(e => e.ParaJson(true))) + "\n]\n");
Console.WriteLine($"{receitas.Count} receitas documentadas em docs/receitas.md");
