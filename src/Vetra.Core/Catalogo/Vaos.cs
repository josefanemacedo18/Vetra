using Vetra.Core.Construcao;
using Vetra.Core.Modelo;
using static Vetra.Core.Construcao.Pecas;

namespace Vetra.Core.Catalogo;

/// <summary>
/// Vãos sem folha: passagens (retangular, arco pleno, arco abatido, ogival), vãos de janela (retangular, arco, óculo),
/// nichos, passa-prato, grelha de ventilação, passagens de tubulação e de duto, vãos em laje/forro/telhado.
/// O shaft que atravessa vários pavimentos é criado pelo comando Vetra › Vãos › Shaft (abertura nativa do Revit).
/// </summary>
public static class Vaos
{
    private const string Z0 = Receita.OrigemZ;
    private const string X0 = Receita.OrigemX;
    private const string Y0 = Receita.OrigemY;

    internal static ReceitaBuilder Base(string id, string nome, string grupo, string descricao, ModeloFamilia modelo, double largura, double altura,
        bool substituirAbertura = false)
    {
        var b = new ReceitaBuilder(id, nome, CategoriaVetra.Vao, modelo, grupo, descricao, substituirAbertura);
        var nativo = modelo is ModeloFamilia.Porta or ModeloFamilia.Janela;
        b.Comprimento("Largura", largura, embutido: nativo ? Embutido.Largura : Embutido.Nenhum, coluna: true, min: 50)
         .Comprimento("Altura", altura, embutido: nativo ? Embutido.Altura : Embutido.Nenhum, coluna: true, min: 50);
        if (modelo == ModeloFamilia.Janela) b.Comprimento("Peitoril", 1100, embutido: Embutido.Peitoril, min: 0);
        b.Comprimento("Parede_Espessura", 150, grupo: GrupoParametro.Construcao, instancia: true, descricao: "Espessura da parede hospedeira (ajuste por instância).")
         .SimNao("Revestimento", false, "Revestimento (requadro) das faces internas do vão.")
         .Comprimento("Revestimento_Espessura", 20, grupo: GrupoParametro.Construcao)
         .SimNao("Guarnicao", false, "Guarnições nas duas faces da parede.")
         .Comprimento("Guarnicao_Largura", 50, grupo: GrupoParametro.Construcao)
         .Comprimento("Guarnicao_Espessura", 10, grupo: GrupoParametro.Construcao)
         .Comprimento("Corte_Prof", 1000, grupo: GrupoParametro.Construcao, descricao: "Profundidade do vazio de recorte (maior que a parede).")
         .Material("Material_Revestimento", "Gesso").Material("Material_Guarnicao", "Madeira")
         .Texto("Uso", "Vão").Texto("Fabricante", "").Texto("Modelo", "")
         .DadosBim("", "")
         .ParametrosVerga(nativo, modelo == ModeloFamilia.Janela);
        return b;
    }

    private static (string Ya, string Yb) Faces(ReceitaBuilder b) => (b.Y("-Parede_Espessura / 2"), b.Y("Parede_Espessura / 2"));

    internal static ReceitaBuilder Duto()
    {
        var b = Base("VAO-DUT", "Vetra Passagem de Duto", "Passagem de instalações", "Vão retangular para passagem de duto, com contramarco.",
            ModeloFamilia.Janela, 400, 250);
        b.SimNao("Contramarco", true, "Contramarco metálico nas faces do vão.").Comprimento("Contramarco_Face", 30, grupo: GrupoParametro.Construcao)
         .Material("Material_Contramarco", "Aço galvanizado").Padrao("Peitoril", 2400).Padrao("Contraverga", 0);
        b.Meta("Vão (sem folha)", 0, "duto", "ar-condicionado", "instalações", "furo").Cobre("Passagem de duto retangular");
        var xe = b.X("-Largura / 2");
        var xd = b.X("Largura / 2");
        var zt = b.Z("Altura");
        var (ya, yb) = Faces(b);
        b.AnelXZ("Contramarco", new RetXZ(xe, xd, Z0, zt), "Contramarco_Face", ya, yb, Est(SubcategoriaVetra.Moldura, "Material_Contramarco", "Contramarco"));
        b.Verga(xe, xd, zt, ya, yb, null);
        b.TipoMedidas().TipoMedidas(("Largura", 600), ("Altura", 300)).TipoMedidas(("Largura", 300), ("Altura", 200));
        return b;
    }

    internal static ReceitaBuilder Tubulacao()
    {
        var b = Base("VAO-TUB", "Vetra Passagem de Tubulação", "Passagem de instalações",
            "Furo circular atravessando a parede (baseado em parede) com luva/camisa opcional.", ModeloFamilia.BaseadaEmParede, 100, 100);
        b.Formula("Altura", "Largura");
        b.Comprimento("Altura_Centro", 500, coluna: true, descricao: "Altura do centro do furo em relação ao nível.")
         .SimNao("Luva", true, "Luva (camisa) de passagem.").Comprimento("Luva_Espessura", 5, grupo: GrupoParametro.Construcao)
         .Material("Material_Luva", "PVC").Padrao("Verga", 0).Padrao("Contraverga", 0);
        b.Meta("Vão (sem folha)", 0, "tubulação", "furo", "luva", "camisa", "hidráulica", "elétrica").Cobre("Passagem de tubulação circular");
        var zc = b.Z("Altura_Centro");
        Contorno Circulo(string r)
        {
            var x0 = b.X($"-({r})");
            var x1 = b.X(r);
            var c = Contorno.Em(x0, zc);
            b.ArcoComBojo(c, new Vertice(x0, zc), new Vertice(x1, zc), r, new Vertice(X0, b.Z(zc, r)));
            b.ArcoComBojo(c, new Vertice(x1, zc), new Vertice(x0, zc), r, new Vertice(X0, b.Z(zc, $"-({r})")));
            return c;
        }
        var (ya, yb) = Faces(b);
        b.Extrusao("Recorte do furo", Eixo.Y, b.Y("-Corte_Prof / 2"), b.Y("Corte_Prof / 2"), Circulo("Largura / 2"), EstiloForma.Corte);
        b.Extrusao("Luva", Eixo.Y, ya, yb, Circulo("Largura / 2"), Est(SubcategoriaVetra.Acessorio, "Material_Luva", "Luva"), Circulo("Largura / 2 - Luva_Espessura"));
        b.TipoMedidas().TipoMedidas(("Largura", 50)).TipoMedidas(("Largura", 150));
        return b;
    }

    // =================================================================== vãos em laje, forro ou telhado

    internal static ReceitaBuilder VaoFace(bool circular)
    {
        var b = new ReceitaBuilder(circular ? "VAO-LAJ-CIR" : "VAO-LAJ-RET", circular ? "Vetra Vão Circular em Laje" : "Vetra Vão Retangular em Laje",
            CategoriaVetra.Vao, ModeloFamilia.BaseadaEmFace, "Vão em laje, forro ou telhado",
            "Recorte em laje, forro ou telhado (baseado em face), com borda e guarda-corpo opcionais.");
        b.Comprimento("Largura", 1000, coluna: true, min: 50);
        if (circular) b.Comprimento("Comprimento", 1000, "Largura");
        else b.Comprimento("Comprimento", 1000, coluna: true, min: 50);
        b.Comprimento("Corte_Prof", 600, grupo: GrupoParametro.Construcao, descricao: "Profundidade do recorte (maior que a laje).")
         .Comprimento("Corte_Topo", 10, grupo: GrupoParametro.Construcao)
         .SimNao("Borda", false, "Borda (requadro) ao redor do vão.").Comprimento("Borda_Altura", 100, grupo: GrupoParametro.Construcao)
         .Comprimento("Borda_Espessura", 100, grupo: GrupoParametro.Construcao)
         .SimNao("Guarda_Corpo", false, "Guarda-corpo de vidro em volta do vão.").Comprimento("Guarda_Corpo_Altura", 1100, grupo: GrupoParametro.Construcao)
         .Comprimento("Guarda_Corpo_Espessura", 12, grupo: GrupoParametro.Construcao)
         .Material("Material_Borda", "Concreto").Material("Material_Guarda_Corpo", "Vidro")
         .Texto("Uso", "Vão em laje").Texto("Fabricante", "").Texto("Modelo", "").DadosBim("", "");
        b.Meta("Vão (sem folha)", 0, "laje", "forro", "telhado", "shaft", "escada", "furo", circular ? "circular" : "retangular");
        b.Cobre(circular ? "Vão circular em laje, forro ou telhado" : "Vão retangular em laje, forro ou telhado");
        var estB = Est(SubcategoriaVetra.Estrutura, "Material_Borda", "Borda");
        var estG = Est(SubcategoriaVetra.Acessorio, "Material_Guarda_Corpo", "Guarda_Corpo");
        var corte = (b.Z("-Corte_Prof"), b.Z("Corte_Topo"));
        if (circular)
        {
            b.Extrusao("Recorte", Eixo.Z, corte.Item1, corte.Item2, Claraboias.Circulo(b, "Largura / 2"), EstiloForma.Corte);
            b.Extrusao("Borda", Eixo.Z, Z0, b.Z("Borda_Altura"), Claraboias.Circulo(b, "Largura / 2 + Borda_Espessura"), estB, Claraboias.Circulo(b, "Largura / 2"));
            b.Extrusao("Guarda-corpo", Eixo.Z, Z0, b.Z("Guarda_Corpo_Altura"), Claraboias.Circulo(b, "Largura / 2 + Guarda_Corpo_Espessura"), estG,
                Claraboias.Circulo(b, "Largura / 2"));
        }
        else
        {
            var xe = b.X("-Largura / 2");
            var xd = b.X("Largura / 2");
            var ya = b.Y("-Comprimento / 2");
            var yb = b.Y("Comprimento / 2");
            b.Caixa("Recorte", Eixo.Z, (xe, xd), (ya, yb), corte, EstiloForma.Corte);
            Contorno Anel(string esp) => Contorno.Retangulo(b.X(xe, $"-{esp}"), b.X(xd, esp), b.Y(ya, $"-{esp}"), b.Y(yb, esp));
            b.Extrusao("Borda", Eixo.Z, Z0, b.Z("Borda_Altura"), Anel("Borda_Espessura"), estB, Contorno.Retangulo(xe, xd, ya, yb));
            b.Extrusao("Guarda-corpo", Eixo.Z, Z0, b.Z("Guarda_Corpo_Altura"), Anel("Guarda_Corpo_Espessura"), estG, Contorno.Retangulo(xe, xd, ya, yb));
            b.Simbolo("Vão diagonal 1", VistaSimbolo.Planta, Contorno.Em(xe, ya).Linha(xd, yb));
            b.Simbolo("Vão diagonal 2", VistaSimbolo.Planta, Contorno.Em(xe, yb).Linha(xd, ya));
        }
        if (circular) b.TipoMedidas().TipoMedidas(("Largura", 300)).TipoMedidas(("Largura", 1500));
        else b.TipoMedidas().TipoMedidas(("Largura", 600), ("Comprimento", 600)).TipoMedidas(("Largura", 1200), ("Comprimento", 2800));
        return b;
    }

    public static IEnumerable<Receita> Todas()
    {
        // passagens, vãos de janela, óculo, nichos e passa-prato agora são vãos de parede cortina (VaosCortina)
        yield return Duto().Cobre("5.4 Vãos de serviço e instalações").Construir();
        yield return Tubulacao().Construir();
        yield return VaoFace(false).Cobre("5.5 Vãos em laje, forro e telhado", "Shaft vertical multipavimento (comando Vetra › Shaft)").Construir();
        yield return VaoFace(true).Construir();
    }
}
