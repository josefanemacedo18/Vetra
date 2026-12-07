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
    IReadOnlyList<string> Usos,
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
    public const string Versao = "1.5.0";

    private static readonly Lazy<Dictionary<string, Receita>> _prototipos = new(() => Todas().ToDictionary(r => r.Id, StringComparer.Ordinal));
    private static readonly Lazy<IReadOnlyList<ItemCatalogo>> _itens = new(() => _prototipos.Value.Values.Select(Resumir).ToList());

    /// <summary>Carrega o catálogo antecipadamente (por exemplo, em segundo plano ao abrir o Revit).</summary>
    public static void Preparar() => _ = _itens.Value;

    /// <summary>Componentes de parede cortina são agrupados juntos, qualquer que seja a categoria Revit.</summary>
    public static CategoriaVetra CategoriaDoCatalogo(Receita r) =>
        r.Categoria != CategoriaVetra.Vao && r.Modelo is ModeloFamilia.PainelCortina or ModeloFamilia.PortaCortina ? CategoriaVetra.Cortina : r.Categoria;

    /// <summary>Gera (novas instâncias de) todas as receitas.</summary>
    public static IEnumerable<Receita> Todas() =>
        Portas.Todas().Concat(Ampliacao.Portas_()).Concat(Imoveis.Portas_())
            .Concat(Janelas.Todas()).Concat(Ampliacao.Janelas_()).Concat(Imoveis.Janelas_())
            .Concat(Claraboias.Todas()).Concat(Ampliacao.Claraboias_()).Concat(Imoveis.Claraboias_())
            .Concat(Cortina.Todas()).Concat(Ampliacao.Cortina_()).Concat(Imoveis.Cortina_())
            .Concat(Vaos.Todas()).Concat(VaosCortina.Todas()).Concat(Imoveis.Vaos_())
            .Concat(Portoes.Todas())
            .Concat(GuardaCorpos.Todas())
            .Concat(Esquadrias.ModelosGrade.Todas())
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
        CategoriaVetra.GuardaCorpo => "Guarda-corpos",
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
        ("VAO-", "Vão (sem folha)"), ("GC-", "Fixa"), ("", "Fixa"),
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
        ("Protecao_Impacto", "Proteção contra impacto / bate-maca"), ("Tipo_Preenchimento", "Preenchimento de portão (barras, chapa, lambril, gradil, ripado)"),
        ("Postigo", "Postigo (porta de pedestre)"), ("Pilares", "Pilares de muro"), ("Cortina_Tiras", "Cortina de tiras de PVC"),
        ("Puxador_Barra", "Puxador vertical"), ("Puxador_Horizontal", "Acessibilidade (NBR 9050)"), ("Olho_Magico", "Olho mágico"),
        ("Guiche", "Guichê / passa-documentos"), ("Passa_Documentos", "Guichê / passa-documentos"), ("Limitador", "Limitador de abertura"),
        ("Persiana_Integrada", "Persiana integrada"), ("Trelica", "Treliça"), ("Escuros", "Escuros (folhas cegas)"), ("Tipo_Cortina", "Cortina transvision"),
    };

    private const string Res = UsosImovel.Residencial, Com = UsosImovel.Comercial, Corp = UsosImovel.Corporativo, Ind = UsosImovel.Industrial,
        Sau = UsosImovel.Saude, Edu = UsosImovel.Educacional, Hot = UsosImovel.Hotelaria, Ins = UsosImovel.Institucional, Seg = UsosImovel.Seguranca,
        His = UsosImovel.Historico;

    /// <summary>Tipos de imóvel indicados por prefixo de código (o primeiro que casar vale) para receitas sem indicação explícita.</summary>
    private static readonly (string Prefixo, string[] Usos)[] RegrasUsos =
    {
        ("POR-GIR-1", new[] { Res, Com, Corp, Sau, Edu, Hot, Ins }), ("POR-GIR-2", new[] { Res, Com, Corp, Sau, Edu, Hot, Ins }),
        ("POR-GIR", new[] { Com, Ins, His }), ("POR-VAI", new[] { Com, Sau, Hot, Ind }), ("POR-PIV", new[] { Res, Corp, Com, Hot }),
        ("POR-COR-E", new[] { Res, Corp, Hot, Sau }), ("POR-COR", new[] { Res, Com, Corp }), ("POR-SAN", new[] { Res, Com }), ("POR-CAM", new[] { Res, Com }),
        ("POR-BAL", new[] { Res, Hot }), ("POR-ELC", new[] { Res, Hot }), ("POR-EMP", new[] { Res, Hot, Com }), ("POR-VID", new[] { Com, Corp, Res }),
        ("POR-GAR", new[] { Res, Ind, Com }), ("POR-GRT", new[] { Com, Corp, Hot, Ins }), ("POR-AUT", new[] { Com, Corp, Sau, Hot, Ins }),
        ("POR-ELE", new[] { Res, Com, Corp, Sau, Hot, Ins }), ("POR-SEG", new[] { Res, Com, Seg }), ("POR-PTA", new[] { Res, Com, Ind }),
        ("POR-TEC", new[] { Com, Corp, Ind, Ins }), ("POR-HOL", new[] { Res, His }), ("POR-LAT", new[] { Res, Com }),
        ("POR-PCF", new[] { Com, Corp, Ind, Sau, Edu, Hot, Ins }), ("POR-ACU", new[] { Corp, Edu, Sau, Hot, Ins }), ("POR-CEL", new[] { Res, Com, Hot }),
        ("POR-ALC", new[] { Res, Com, Corp, Ind }), ("POR-", new[] { Res, Com }),
        ("JAN-VIT", new[] { Com }), ("JAN-CF", new[] { Com, Corp, Ind, Sau, Ins }), ("JAN-SEG", new[] { Seg, Com, Res }), ("JAN-GUI", new[] { Res, His }),
        ("JAN-ARC", new[] { Res, His, Ins }), ("JAN-ARA", new[] { Res, His, Ins }), ("JAN-OGI", new[] { His, Ins }), ("JAN-ROS", new[] { His, Ins }),
        ("JAN-LAN", new[] { His, Ins }), ("JAN-PAL", new[] { Res, His, Ins }), ("JAN-MLU", new[] { Res, His }), ("JAN-RED", new[] { Res, His, Com }),
        ("JAN-BAY", new[] { Res }), ("JAN-BOW", new[] { Res }), ("JAN-CLE", new[] { Ind, Edu, Com, Ins }), ("JAN-EGR", new[] { Res, Edu, Hot }),
        ("JAN-ENV", new[] { Res }), ("JAN-VTR", new[] { Res, Com, Ind }), ("JAN-VEN", new[] { Res, Ind }), ("JAN-PT", new[] { Res, Corp, Hot }),
        ("JAN-CAN", new[] { Res, Corp }), ("JAN-", new[] { Res, Com, Corp, Edu, Sau, Hot }),
        ("CLA-SHD", new[] { Ind, Com }), ("CLA-MON", new[] { Ind, Com }), ("CLA-LAN-EXA", new[] { Ind, Com }), ("CLA-FUM", new[] { Ind, Com, Corp, Ins }),
        ("CLA-ATR", new[] { Com, Corp, Ins, Hot }), ("CLA-TUB", new[] { Res, Com, Ind }), ("CLA-JTE", new[] { Res }), ("CLA-ESC", new[] { Res, Com, Ind }),
        ("CLA-", new[] { Res, Com, Corp, Ind, Edu, Ins }),
        ("COR-", new[] { Corp, Com, Hot, Sau, Edu, Ins }),
        ("VAO-PPR", new[] { Res, Com, Hot }), ("VAO-DUT", new[] { Com, Corp, Ind, Sau }), ("VAO-TUB", new[] { Res, Com, Corp, Ind, Sau }),
        ("VAO-NIC", new[] { Res, Hot }), ("VAO-", new[] { Res, Com, Corp, Ind, Ins }),
        ("", new[] { Res, Com, Corp }),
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
        if (r.Usos.Count == 0) r.Usos.AddRange(RegrasUsos.First(x => r.Id.StartsWith(x.Prefixo, StringComparison.Ordinal)).Usos);
        if (r.Parametro("Usos_Indicados") == null)
            r.Parametros.Add(new Parametro
            {
                Nome = "Usos_Indicados", Tipo = TipoParametro.Texto, PadraoTexto = string.Join(", ", r.Usos), Grupo = GrupoParametro.Dados,
                Descricao = "Tipos de imóvel indicados (para tabelas e filtros).",
            });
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
        // modelo de maçaneta conforme a abertura (concha em portas de correr, puxador tubular em pivotantes e de vidro)
        if (r.Parametro(Construcao.Ferragens.ParametroModelo) is { Padrao: 1 } pm)
            pm.Padrao = (int)Construcao.Ferragens.ModeloPadrao(r.Movimento, r.Id);
        // portas externas usam o código de portas externas
        if (r.Categoria == CategoriaVetra.Porta && r.Parametro("Codigo_Uniformat") is { } uni && uni.PadraoTexto == Comuns.UniPortasInternas
            && r.Parametro("Uso")?.PadraoTexto is { } uso && !uso.Contains("Interna") && !uso.Contains("Técnica") && !uso.Contains("técnico"))
            uni.PadraoTexto = Comuns.UniPortasExternas;
        return r;
    }

    private static ItemCatalogo Resumir(Receita r)
    {
        string Txt(string p) => r.Parametro(p)?.PadraoTexto ?? "";
        var material = new[] { "Material_Folha", "Material_Marco", "Material_Caixilho", "Material_Painel", "Material_Revestimento", "Material_Moldura", "Material_Preenchimento", "Material_Vidro" }
            .Select(Txt).FirstOrDefault(t => t.Length > 0) ?? "";
        var uso = Txt("Uso");
        if (uso.Length == 0) uso = r.Categoria switch { CategoriaVetra.Vao => "Vão", CategoriaVetra.GuardaCorpo => "Guarda-corpo", _ => "Externa" };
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
            .Concat(r.Etiquetas).Concat(recursos).Concat(r.Usos).Concat(r.Cobertura));
        var f = new FacetasCatalogo(r.Movimento, r.Folhas, material, uso, recursos, r.Usos.ToList(), lmin, lmax, amin, amax, texto);
        return new ItemCatalogo(r.Id, CategoriaDoCatalogo(r), r.Categoria, r.Modelo, r.Grupo, r.Nome, r.Descricao, r.Cobertura.ToList(), f);
    }
}
