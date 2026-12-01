using Vetra.Core.Modelo;
using static Vetra.Core.Construcao.Pecas;

namespace Vetra.Core.Construcao;

/// <summary>Parâmetros e peças comuns a várias categorias: dados BIM, verga e contraverga.</summary>
public static class Comuns
{
    /// <summary>Códigos de classificação OmniClass (tabela 23, produtos) usados como padrão.</summary>
    public const string OmniPortas = "23-17 11 00";
    public const string OmniJanelas = "23-17 13 00";
    public const string OmniClaraboias = "23-17 17 00";

    /// <summary>Códigos UNIFORMAT II (ASTM E1557).</summary>
    public const string UniJanelasExternas = "B2020";
    public const string UniPortasExternas = "B2030";
    public const string UniAberturasCobertura = "B3020";
    public const string UniPortasInternas = "C1020";

    /// <summary>Dados de classificação e identificação para BIM (gravados como parâmetros compartilhados).</summary>
    public static ReceitaBuilder DadosBim(this ReceitaBuilder b, string omniclass, string uniformat)
    {
        b.Texto("Classificacao_OmniClass", omniclass, "Código OmniClass (tabela 23 — produtos).", GrupoParametro.Identidade)
         .Texto("Classificacao_NBR15965", "", "Código ABNT NBR 15965 (preencher conforme o padrão do escritório).", GrupoParametro.Identidade)
         .Texto("Codigo_Uniformat", uniformat, "Código UNIFORMAT II (ASTM E1557); também gravado no Código de montagem do Revit.", GrupoParametro.Identidade)
         .Texto("Codigo_Fabricante", "", "Código do produto no catálogo do fabricante.", GrupoParametro.Identidade)
         .Texto("URL_Produto", "", "Página do produto ou ficha técnica.", GrupoParametro.Identidade);
        return b;
    }

    /// <summary>Parâmetros de verga e contraverga (concreto sobre e sob o vão).</summary>
    public static ReceitaBuilder ParametrosVerga(this ReceitaBuilder b, bool verga, bool contraverga)
    {
        b.SimNao("Verga", verga, "Verga de concreto sobre o vão.", grupo: GrupoParametro.Construcao)
         .SimNao("Contraverga", contraverga, "Contraverga sob o vão (janelas e vãos elevados).", grupo: GrupoParametro.Construcao)
         .Comprimento("Verga_Altura", 100, grupo: GrupoParametro.Construcao, descricao: "Altura da verga e da contraverga (mínimo usual 10 cm).")
         .Comprimento("Verga_Transpasse", 300, grupo: GrupoParametro.Construcao,
             descricao: "Quanto a verga ultrapassa o vão de cada lado (prática usual 30 cm; confira o projeto estrutural).")
         .Material("Material_Verga", "Concreto");
        return b;
    }

    /// <summary>Verga acima de <paramref name="zTopo"/> e, opcionalmente, contraverga abaixo de <paramref name="zBase"/>.</summary>
    public static void Verga(this ReceitaBuilder b, string xe, string xd, string zTopo, string ya, string yb, string? zBase)
    {
        var x = (b.X(xe, "-Verga_Transpasse"), b.X(xd, "Verga_Transpasse"));
        b.Caixa("Verga", Eixo.X, x, (ya, yb), (zTopo, b.Z(zTopo, "Verga_Altura")), Est(SubcategoriaVetra.Estrutura, "Material_Verga", "Verga"));
        if (zBase != null)
            b.Caixa("Contraverga", Eixo.X, x, (ya, yb), (b.Z(zBase, "-Verga_Altura"), zBase), Est(SubcategoriaVetra.Estrutura, "Material_Verga", "Contraverga"));
    }
}
