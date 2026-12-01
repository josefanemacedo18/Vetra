using System.Text.RegularExpressions;
using Vetra.Core.Construcao;
using Vetra.Core.Modelo;

namespace Vetra.Core.Catalogo;

/// <summary>Informações usadas nos filtros e na busca do catálogo.</summary>
public sealed record FacetasCatalogo(
    string Movimento,
    int Folhas,
    string Material,
    string Uso,
    IReadOnlyList<string> Recursos,
    double LarguraMin,
    double LarguraMax,
    double AlturaMin,
    double AlturaMax,
    string TextoBusca);

/// <summary>Resumo de um item do catálogo (sem a geometria).</summary>
/// <param name="Categoria">Grupo do catálogo (componentes de parede cortina ficam em <see cref="CategoriaVetra.Cortina"/>).</param>
/// <param name="CategoriaRevit">Categoria da família no Revit.</param>
public sealed record ItemCatalogo(string Id, CategoriaVetra Categoria, CategoriaVetra CategoriaRevit, ModeloFamilia Modelo, string Grupo, string Nome,
    string Descricao, IReadOnlyList<string> Cobertura, FacetasCatalogo Facetas);

/// <summary>Registro de todas as receitas do Vetra.</summary>
public static class CatalogoVetra
{
    public const string Versao = "1.1.0";

    private static readonly Lazy<Dictionary<string, Receita>> _prototipos = new(() => Todas().ToDictionary(r => r.Id, StringComparer.Ordinal));
    private static readonly Lazy<IReadOnlyList<ItemCatalogo>> _itens = new(() => _prototipos.Value.Values.Select(Resumir).ToList());

    /// <summary>Carrega o catálogo antecipadamente (por exemplo, em segundo plano ao abrir o Revit).</summary>
    public static void Preparar() => _ = _itens.Value;

    /// <summary>Componentes de parede cortina são agrupados juntos, qualquer que seja a categoria Revit.</summary>
    public static CategoriaVetra CategoriaDoCatalogo(Receita r) =>
        r.Modelo is ModeloFamilia.PainelCortina or ModeloFamilia.PortaCortina ? CategoriaVetra.Cortina : r.Categoria;

    /// <summary>Gera (novas instâncias de) todas as receitas.</summary>
    public static IEnumerable<Receita> Todas() =>
        Portas.Todas().Concat(Ampliacao.Portas_())
            .Concat(Janelas.Todas()).Concat(Ampliacao.Janelas_())
            .Concat(Claraboias.Todas()).Concat(Ampliacao.Claraboias_())
            .Concat(Cortina.Todas()).Concat(Ampliacao.Cortina_())
            .Concat(Vaos.Todas())
            .Select(Finalizar);

    public static IReadOnlyList<ItemCatalogo> Itens => _itens.Value;

    /// <summary>Cria uma nova receita a partir do identificador.</summary>
    public static Receita Criar(string id) =>
        _prototipos.Value.TryGetValue(id, out var r) ? r.Clonar() : throw new KeyNotFoundException($"Receita '{id}' não existe no catálogo Vetra.");

    public static string NomeCategoria(CategoriaVetra c) => c switch
    {
        CategoriaVetra.Porta => "Portas",
        CategoriaVetra.Janela => "Janelas",
        CategoriaVetra.Claraboia => "Claraboias",
        CategoriaVetra.Cortina => "Parede cortina",
        _ => "Vãos",
    };

    // =================================================================== pós-processamento

    private static readonly (string Prefixo, string Movimento)[] RegrasMovimento =
    {
        ("POR-VAI", "Vaivém"), ("POR-PIV", "Pivotante"), ("POR-VID-PP", "Pivotante"), ("COR-POR-PIV", "Pivotante"),
        ("POR-COR", "Correr"), ("POR-BAL-C", "Correr"), ("POR-AUT-C", "Correr"), ("POR-ELE", "Correr"), ("POR-PTA-COR", "Correr"), ("COR-POR-COR", "Correr"),
        ("POR-SAN", "Dobrável (camarão)"), ("POR-GAR-ENR", "Enrolar"), ("POR-PTA-ENR", "Enrolar"), ("POR-GAR-SEC", "Seccional"),
        ("POR-GAR-BAS", "Basculante"), ("POR-PTA-BAS", "Basculante"), ("POR-GRT", "Giratória"),
        ("POR-", "Giro"), ("COR-POR", "Giro"),
        ("JAN-COR", "Correr"), ("JAN-VTR-COR", "Correr"), ("JAN-PT-COR", "Correr"), ("JAN-VEN-COR", "Correr"), ("COR-JAN-COR", "Correr"),
        ("JAN-GUI", "Guilhotina"), ("JAN-GIR", "Giro"), ("JAN-PT-GIR", "Giro"), ("JAN-SEG-BLI", "Giro"), ("JAN-SEG-GRA", "Giro"), ("JAN-SEG-AE", "Giro"),
        ("JAN-ARC-G", "Giro"), ("COR-JAN-GIR", "Giro"), ("JAN-MAX", "Maxim-ar"), ("COR-JAN-MAX", "Maxim-ar"), ("JAN-BAS", "Basculante"), ("JAN-VTR", "Basculante"),
        ("JAN-PIV", "Pivotante"), ("JAN-OSC", "Oscilo-batente"), ("JAN-VEN", "Veneziana (lâminas)"), ("JAN-", "Fixa"), ("COR-JAN", "Fixa"), ("COR-PNL", "Fixa"),
        ("CLA-BAS", "Basculante"), ("CLA-ABR-PIV", "Pivotante"), ("CLA-ABR-PRO", "Projetante"), ("CLA-ABR-DES", "Deslizante"), ("CLA-", "Fixa"),
        ("VAO-", "Vão (sem folha)"),
    };

    private static readonly (string Parametro, string Recurso)[] RegrasRecurso =
    {
        ("Bandeira", "Bandeira"), ("Tipo_Folha", "Tipos de folha (lisa, visor, veneziana, vidro, lambril...)"), ("Grade", "Grade de proteção"),
        ("Tela", "Tela mosquiteira"), ("Persiana_Fechada", "Persiana integrada"), ("Motor", "Motor"), ("Sensor", "Sensor"), ("Sensor_Chuva", "Sensor de chuva"),
        ("Guarda_Corpo", "Guarda-corpo"), ("Verga", "Verga e contraverga"), ("Antipanico", "Barra antipânico"), ("Mola_Aerea", "Mola aérea"),
        ("Divisoes_V", "Divisões de vidro"), ("Divisoes_X", "Divisões de vidro"), ("Laminas", "Lâminas"), ("Laminas_Folha", "Lâminas"),
        ("Prateleiras", "Prateleiras"), ("Revestimento", "Revestimento do vão"), ("Brise", "Brise"), ("Rodizios", "Rodízios aparentes"),
        ("Operador", "Operador automático"), ("Soleira", "Soleira"), ("Guarnicao", "Guarnição"), ("Peitoril_Externo", "Peitoril externo"),
        ("Luva", "Luva de passagem"), ("Contramarco", "Contramarco"), ("Difusor", "Difusor"), ("Puxador", "Puxador"),
    };

    /// <summary>Completa metadados, parâmetro Tipo_Abertura e códigos de classificação.</summary>
    public static Receita Finalizar(Receita r)
    {
        if (string.IsNullOrEmpty(r.Movimento))
            r.Movimento = RegrasMovimento.First(x => r.Id.StartsWith(x.Prefixo, StringComparison.Ordinal)).Movimento;
        if (r.Folhas == 0 && r.Movimento != "Fixa" && r.Movimento != "Vão (sem folha)")
        {
            var m = Regex.Match(r.Nome, @"(\d+) (Folhas?|Alas|Painéis)");
            r.Folhas = m.Success ? int.Parse(m.Groups[1].Value) : 1;
        }
        if (r.Parametro("Tipo_Abertura") == null)
            r.Parametros.Add(new Parametro
            {
                Nome = "Tipo_Abertura", Tipo = TipoParametro.Texto, PadraoTexto = r.Movimento, Grupo = GrupoParametro.Dados,
                Descricao = "Tipo de movimento/abertura (para tabelas).",
            });
        if (r.Parametro("Numero_Folhas") == null)
            r.Parametros.Add(new Parametro
            {
                Nome = "Numero_Folhas", Tipo = TipoParametro.Inteiro, Padrao = r.Folhas, Grupo = GrupoParametro.Dados, Minimo = 0, Maximo = 20,
                Descricao = "Número de folhas (para tabelas).",
            });
        // portas externas usam o código de portas externas
        if (r.Categoria == CategoriaVetra.Porta && r.Parametro("Codigo_Uniformat") is { } uni && uni.PadraoTexto == Comuns.UniPortasInternas
            && r.Parametro("Uso")?.PadraoTexto is { } uso && !uso.Contains("Interna") && !uso.Contains("Técnica") && !uso.Contains("técnico"))
            uni.PadraoTexto = Comuns.UniPortasExternas;
        return r;
    }

    private static ItemCatalogo Resumir(Receita r)
    {
        string Txt(string p) => r.Parametro(p)?.PadraoTexto ?? "";
        var material = new[] { "Material_Folha", "Material_Marco", "Material_Caixilho", "Material_Painel", "Material_Revestimento", "Material_Moldura", "Material_Vidro" }
            .Select(Txt).FirstOrDefault(t => t.Length > 0) ?? "";
        var uso = Txt("Uso");
        if (uso.Length == 0) uso = r.Categoria switch { CategoriaVetra.Vao => "Vão", _ => "Externa" };
        var recursos = RegrasRecurso.Where(x => r.Parametro(x.Parametro) != null).Select(x => x.Recurso).ToList();
        if (r.Parametro("Resistencia_Fogo") is { Padrao: > 0 }) recursos.Add("Corta-fogo");
        if (r.Parametro("Isolamento_Acustico_Rw") is { Padrao: > 0 }) recursos.Add("Acústica");
        if (r.SubstituirAberturaDoModelo) recursos.Add("Forma especial");
        recursos = recursos.Distinct().ToList();

        double lmin = double.MaxValue, lmax = 0, amin = double.MaxValue, amax = 0;
        var segundo = r.Parametro("Altura") != null && r.Categoria != CategoriaVetra.Claraboia ? "Altura" : "Comprimento";
        foreach (var t in r.Tipos)
        {
            try
            {
                var a = AvaliacaoReceita.Avaliar(r, t);
                var l = a.Numero("Largura");
                lmin = Math.Min(lmin, l);
                lmax = Math.Max(lmax, l);
                if (r.Parametro(segundo) != null)
                {
                    var h = a.Numero(segundo);
                    amin = Math.Min(amin, h);
                    amax = Math.Max(amax, h);
                }
            }
            catch
            {
                // tipos inválidos são apontados pelo validador
            }
        }
        if (lmin == double.MaxValue) lmin = 0;
        if (amin == double.MaxValue) amin = 0;
        var texto = string.Join(" ", new[] { r.Id, r.Nome, r.Grupo, r.Descricao, r.Movimento, material, uso }
            .Concat(r.Etiquetas).Concat(recursos).Concat(r.Cobertura));
        var f = new FacetasCatalogo(r.Movimento, r.Folhas, material, uso, recursos, lmin, lmax, amin, amax, texto);
        return new ItemCatalogo(r.Id, CategoriaDoCatalogo(r), r.Categoria, r.Modelo, r.Grupo, r.Nome, r.Descricao, r.Cobertura.ToList(), f);
    }
}
