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

    // =================================================================== vãos em parede (passagem e janela)

    internal enum FormaVao { Retangular, ArcoPleno, ArcoAbatido, Ogival, Oculo }

    internal static ReceitaBuilder VaoParede(string id, string nome, string descricao, bool passagem, FormaVao forma)
    {
        var (l, h) = (passagem, forma) switch
        {
            (true, FormaVao.Retangular) => (900.0, 2100.0),
            (true, _) => (1200, 2500),
            (false, FormaVao.Oculo) => (600, 600),
            _ => (1000, 1200),
        };
        var b = Base(id, nome, passagem ? "Vão de passagem" : "Vão de janela", descricao, passagem ? ModeloFamilia.Porta : ModeloFamilia.Janela, l, h,
            substituirAbertura: forma != FormaVao.Retangular);
        if (forma == FormaVao.Oculo) b.Formula("Altura", "Largura");
        if (forma == FormaVao.ArcoAbatido)
            b.Comprimento("Flecha", 300, coluna: true, descricao: "Altura do arco (flecha).")
             .Comprimento("Raio_Arco", 0, "(Largura ^ 2 / 4 + Flecha ^ 2) / (2 * Flecha)", GrupoParametro.Construcao);
        b.Padrao("Revestimento", 1);
        b.Meta("Vão (sem folha)", 0, "vão", "abertura", passagem ? "passagem" : "janela", forma.ToString().ToLowerInvariant());
        var xe = b.X("-Largura / 2");
        var xd = b.X("Largura / 2");
        var zt = b.Z("Altura");
        var (ya, yb) = Faces(b);
        var e = "Revestimento_Espessura";
        var xei = b.X(xe, e);
        var xdi = b.X(xd, $"-{e}");
        var est = Est(SubcategoriaVetra.Guarnicao, "Material_Revestimento", "Revestimento");

        // perfil externo (recorte) e perfil do revestimento
        Contorno Externo()
        {
            switch (forma)
            {
                case FormaVao.ArcoPleno:
                {
                    var zs = b.Z("Altura - Largura / 2");
                    var c = Contorno.Em(xe, Z0).Linha(xd, Z0).Linha(xd, zs);
                    b.ArcoComBojo(c, new Vertice(xd, zs), new Vertice(xe, zs), "Largura / 2", new Vertice(X0, zt));
                    return c.Fechar();
                }
                case FormaVao.ArcoAbatido:
                {
                    var zs = b.Z("Altura - Flecha");
                    var c = Contorno.Em(xe, Z0).Linha(xd, Z0).Linha(xd, zs);
                    b.ArcoComBojo(c, new Vertice(xd, zs), new Vertice(xe, zs), "Raio_Arco", new Vertice(X0, zt));
                    return c.Fechar();
                }
                case FormaVao.Ogival:
                {
                    var zs = b.Z("Altura - Largura * sqrt(3) / 2");
                    var c = Contorno.Em(xe, Z0).Linha(xd, Z0).Linha(xd, zs);
                    b.ArcoPeloCentro(c, new Vertice(xd, zs), new Vertice(X0, zt), new Vertice(xe, zs), "Largura");
                    b.ArcoPeloCentro(c, new Vertice(X0, zt), new Vertice(xe, zs), new Vertice(xd, zs), "Largura");
                    return c.Fechar();
                }
                case FormaVao.Oculo:
                {
                    var zc = b.Z("Largura / 2");
                    var c = Contorno.Em(xe, zc);
                    b.ArcoComBojo(c, new Vertice(xe, zc), new Vertice(xd, zc), "Largura / 2", new Vertice(X0, zt));
                    b.ArcoComBojo(c, new Vertice(xd, zc), new Vertice(xe, zc), "Largura / 2", new Vertice(X0, Z0));
                    return c;
                }
                default:
                    return Contorno.Retangulo(xe, xd, Z0, zt);
            }
        }

        // revestimento: em "U" nas passagens (sem piso) e em anel nos vãos de janela
        switch (forma)
        {
            case FormaVao.Retangular when passagem:
            {
                var zti = b.Z(zt, $"-{e}");
                b.Extrusao("Revestimento do vão", Eixo.Y, ya, yb,
                    Contorno.Poligono((xe, Z0), (xei, Z0), (xei, zti), (xdi, zti), (xdi, Z0), (xd, Z0), (xd, zt), (xe, zt)), est);
                break;
            }
            case FormaVao.Retangular:
                b.AnelXZ("Revestimento do vão", new RetXZ(xe, xd, Z0, zt), e, ya, yb, est);
                break;
            case FormaVao.ArcoPleno:
            {
                var zs = b.Z("Altura - Largura / 2");
                var zti = b.Z(zt, $"-{e}");
                var c = passagem ? Contorno.Em(xe, Z0).Linha(xei, Z0).Linha(xei, zs) : Contorno.Em(xei, zs);
                b.ArcoComBojo(c, new Vertice(xei, zs), new Vertice(xdi, zs), $"Largura / 2 - {e}", new Vertice(X0, zti));
                if (passagem)
                {
                    c.Linha(xdi, Z0).Linha(xd, Z0).Linha(xd, zs);
                    b.ArcoComBojo(c, new Vertice(xd, zs), new Vertice(xe, zs), "Largura / 2", new Vertice(X0, zt));
                    b.Extrusao("Revestimento do vão", Eixo.Y, ya, yb, c.Fechar(), est);
                }
                else
                {
                    var z0i = b.Z(e);
                    c.Linha(xdi, z0i).Linha(xei, z0i).Fechar();
                    b.Extrusao("Revestimento do vão", Eixo.Y, ya, yb, Externo(), est, c);
                }
                break;
            }
            case FormaVao.ArcoAbatido:
            {
                var zs = b.Z("Altura - Flecha");
                var zsi = b.Z($"Altura - Raio_Arco + sqrt((Raio_Arco - {e}) ^ 2 - (Largura / 2 - {e}) ^ 2)");
                var zti = b.Z(zt, $"-{e}");
                var c = Contorno.Em(xe, Z0).Linha(xei, Z0).Linha(xei, zsi);
                b.ArcoComBojo(c, new Vertice(xei, zsi), new Vertice(xdi, zsi), $"Raio_Arco - {e}", new Vertice(X0, zti));
                c.Linha(xdi, Z0).Linha(xd, Z0).Linha(xd, zs);
                b.ArcoComBojo(c, new Vertice(xd, zs), new Vertice(xe, zs), "Raio_Arco", new Vertice(X0, zt));
                b.Extrusao("Revestimento do vão", Eixo.Y, ya, yb, c.Fechar(), est);
                break;
            }
            case FormaVao.Ogival:
            {
                var zs = b.Z("Altura - Largura * sqrt(3) / 2");
                var zai = b.Z($"Altura - Largura * sqrt(3) / 2 + sqrt((Largura - {e}) ^ 2 - Largura ^ 2 / 4)");
                var c = Contorno.Em(xe, Z0).Linha(xei, Z0).Linha(xei, zs);
                b.ArcoPeloCentro(c, new Vertice(xei, zs), new Vertice(X0, zai), new Vertice(xd, zs), $"Largura - {e}");
                b.ArcoPeloCentro(c, new Vertice(X0, zai), new Vertice(xdi, zs), new Vertice(xe, zs), $"Largura - {e}");
                c.Linha(xdi, Z0).Linha(xd, Z0).Linha(xd, zs);
                b.ArcoPeloCentro(c, new Vertice(xd, zs), new Vertice(X0, zt), new Vertice(xe, zs), "Largura");
                b.ArcoPeloCentro(c, new Vertice(X0, zt), new Vertice(xe, zs), new Vertice(xd, zs), "Largura");
                b.Extrusao("Revestimento do vão", Eixo.Y, ya, yb, c.Fechar(), est);
                break;
            }
            case FormaVao.Oculo:
            {
                var zc = b.Z("Largura / 2");
                var r = $"Largura / 2 - {e}";
                var ci = Contorno.Em(xei, zc);
                b.ArcoComBojo(ci, new Vertice(xei, zc), new Vertice(xdi, zc), r, new Vertice(X0, b.Z(zt, $"-{e}")));
                b.ArcoComBojo(ci, new Vertice(xdi, zc), new Vertice(xei, zc), r, new Vertice(X0, b.Z(e)));
                b.Extrusao("Revestimento do vão", Eixo.Y, ya, yb, Externo(), est, ci);
                break;
            }
        }
        if (forma != FormaVao.Retangular)
            b.Extrusao("Recorte da parede", Eixo.Y, b.Y("-Corte_Prof / 2"), b.Y("Corte_Prof / 2"), Externo(), EstiloForma.Corte);
        if (forma == FormaVao.Retangular && passagem) Portas.Guarnicoes(b, xe, xd, zt, ya, yb);
        else if (forma == FormaVao.Retangular)
        {
            var g = Est(SubcategoriaVetra.Guarnicao, "Material_Guarnicao", "Guarnicao");
            var ro = new RetXZ(b.X(xe, "-Guarnicao_Largura"), b.X(xd, "Guarnicao_Largura"), b.Z("-Guarnicao_Largura"), b.Z(zt, "Guarnicao_Largura"));
            b.Extrusao("Guarnição face interna", Eixo.Y, b.Y(ya, "-Guarnicao_Espessura"), ya, Contorno.Retangulo(ro.X0, ro.X1, ro.Z0, ro.Z1), g, Contorno.Retangulo(xe, xd, Z0, zt));
            b.Extrusao("Guarnição face externa", Eixo.Y, yb, b.Y(yb, "Guarnicao_Espessura"), Contorno.Retangulo(ro.X0, ro.X1, ro.Z0, ro.Z1), g, Contorno.Retangulo(xe, xd, Z0, zt));
        }
        b.Verga(xe, xd, zt, ya, yb, passagem ? null : Z0);
        b.TipoMedidas();
        if (forma == FormaVao.Oculo) b.TipoMedidas(("Largura", 900));
        else b.TipoMedidas(("Largura", l + 300)).TipoMedidas(("Altura", h + 300));
        return b;
    }

    // =================================================================== nichos

    internal static ReceitaBuilder Nicho(bool arco)
    {
        var b = Base(arco ? "VAO-NIC-ARC" : "VAO-NIC-RET", arco ? "Vetra Nicho em Arco" : "Vetra Nicho Retangular", "Nicho",
            "Nicho embutido na parede (baseado em parede): recorte com profundidade, fundo revestido e prateleiras opcionais.",
            ModeloFamilia.BaseadaEmParede, 400, 600);
        b.Comprimento("Altura_Base", 1000, coluna: true, descricao: "Altura da base do nicho em relação ao nível.")
         .Comprimento("Profundidade", 100, coluna: true, descricao: "Profundidade do nicho a partir da face da parede.")
         .Inteiro("Prateleiras", 0, 0, 4, "Quantidade de prateleiras.")
         .Comprimento("Prateleira_Espessura", 20, grupo: GrupoParametro.Construcao)
         .Material("Material_Prateleira", "Vidro").Padrao("Revestimento", 1).Padrao("Revestimento_Espessura", 10)
         .PadraoTexto("Material_Revestimento", "Porcelanato").PadraoTexto("Uso", "Nicho");
        b.Meta("Vão (sem folha)", 0, "nicho", "embutido", "banheiro", "prateleira", arco ? "arco" : "retangular");
        b.Cobre(arco ? "Nicho em arco" : "Nicho retangular");
        var xe = b.X("-Largura / 2");
        var xd = b.X("Largura / 2");
        var zb = b.Z("Altura_Base");
        var zt = b.Z(zb, "Altura");
        var yf = b.Y("-Parede_Espessura / 2");
        var yp = b.Y(yf, "Profundidade");
        Contorno Perfil()
        {
            if (!arco) return Contorno.Retangulo(xe, xd, zb, zt);
            var zs = b.Z(zt, "-Largura / 2");
            var c = Contorno.Em(xe, zb).Linha(xd, zb).Linha(xd, zs);
            b.ArcoComBojo(c, new Vertice(xd, zs), new Vertice(xe, zs), "Largura / 2", new Vertice(X0, zt));
            return c.Fechar();
        }
        b.Extrusao("Recorte do nicho", Eixo.Y, yf, yp, Perfil(), EstiloForma.Corte);
        b.Extrusao("Fundo do nicho", Eixo.Y, b.Y(yp, "-Revestimento_Espessura"), yp, Perfil(), Est(SubcategoriaVetra.Guarnicao, "Material_Revestimento", "Revestimento"));
        var zTopoRet = arco ? b.Z(zt, "-Largura / 2") : zt;
        var dz = b.Dist(zb, zTopoRet);
        for (var i = 1; i <= 4; i++)
        {
            var z = b.Z(zb, Expressoes.Expressao.Sub(Expressoes.Expressao.Canonica($"({dz}) * {i} / (Prateleiras + 1)"), "Prateleira_Espessura / 2"));
            b.Caixa($"Prateleira {i}", Eixo.X, (xe, xd), (yf, b.Y(yp, "-Revestimento_Espessura")), (z, b.Z(z, "Prateleira_Espessura")),
                Est(SubcategoriaVetra.Acessorio, "Material_Prateleira", $"Prateleiras > {i - 1}"));
        }
        if (arco) b.TipoMedidas().TipoMedidas(("Largura", 300), ("Altura", 450)).TipoMedidas(("Largura", 600), ("Altura", 900), ("Prateleiras", 1));
        else b.TipoMedidas().TipoMedidas(("Largura", 300), ("Altura", 300)).TipoMedidas(("Largura", 900), ("Altura", 400), ("Prateleiras", 1));
        return b;
    }

    // =================================================================== passa-prato, grelha, duto e tubulação

    internal static ReceitaBuilder PassaPrato()
    {
        var b = Base("VAO-PPR", "Vetra Passa-Prato", "Passa-prato", "Vão de serviço entre cozinha e sala com bancada atravessando a parede.",
            ModeloFamilia.Janela, 1000, 600);
        b.Comprimento("Bancada_Espessura", 30, grupo: GrupoParametro.Construcao).Comprimento("Bancada_Projecao", 250, grupo: GrupoParametro.Construcao)
         .Comprimento("Bancada_Aba", 50, grupo: GrupoParametro.Construcao).Material("Material_Bancada", "Granito")
         .Padrao("Peitoril", 900).Padrao("Revestimento", 1);
        b.Meta("Vão (sem folha)", 0, "passa-prato", "cozinha", "bancada").Cobre("Passa-prato (vão de serviço com bancada)");
        var xe = b.X("-Largura / 2");
        var xd = b.X("Largura / 2");
        var zt = b.Z("Altura");
        var (ya, yb) = Faces(b);
        b.AnelXZ("Revestimento do vão", new RetXZ(xe, xd, Z0, zt), "Revestimento_Espessura", ya, yb, Est(SubcategoriaVetra.Guarnicao, "Material_Revestimento", "Revestimento"));
        b.Caixa("Bancada", Eixo.X, (b.X(xe, "-Bancada_Aba"), b.X(xd, "Bancada_Aba")), (b.Y(ya, "-Bancada_Projecao"), b.Y(yb, "Bancada_Projecao")),
            (b.Z("-Bancada_Espessura"), Z0), Est(SubcategoriaVetra.Peitoril, "Material_Bancada"));
        b.Verga(xe, xd, zt, ya, yb, b.Z("-Bancada_Espessura"));
        b.TipoMedidas().TipoMedidas(("Largura", 1500)).TipoMedidas(("Largura", 800), ("Altura", 500));
        return b;
    }

    internal static ReceitaBuilder Grelha()
    {
        var b = Base("VAO-VEN", "Vetra Grelha de Ventilação", "Ventilação", "Vão de ventilação permanente com moldura, lâminas e tela.",
            ModeloFamilia.Janela, 400, 300);
        b.Inteiro("Laminas", 6, 2, 15, "Quantidade de lâminas.").Comprimento("Lamina_Espessura", 8, grupo: GrupoParametro.Construcao)
         .Comprimento("Moldura_Face", 25, grupo: GrupoParametro.Construcao).Comprimento("Grelha_Prof", 40, grupo: GrupoParametro.Construcao)
         .SimNao("Tela", true, "Tela contra insetos.").Material("Material_Grelha", "Alumínio branco").Material("Material_Tela", "Tela mosquiteira")
         .Padrao("Peitoril", 2000).Padrao("Verga", 0).Padrao("Contraverga", 0);
        b.Meta("Vão (sem folha)", 0, "grelha", "ventilação permanente", "veneziana fixa").Cobre("Grelha de ventilação permanente");
        var xe = b.X("-Largura / 2");
        var xd = b.X("Largura / 2");
        var zt = b.Z("Altura");
        var (_, yb) = Faces(b);
        var yg0 = b.Y(yb, "-Grelha_Prof");
        var ri = b.AnelXZ("Moldura da grelha", new RetXZ(xe, xd, Z0, zt), "Moldura_Face", yg0, yb, Est(SubcategoriaVetra.Moldura, "Material_Grelha"));
        b.Laminas("Lâmina", ri, yg0, yb, "Laminas", 15, "Lamina_Espessura", "Material_Grelha", null, SubcategoriaVetra.Acessorio);
        b.CaixaXZ("Tela", ri, yg0, b.Y(yg0, "Lamina_Espessura / 4"), Est(SubcategoriaVetra.Acessorio, "Material_Tela", "Tela"));
        b.TipoMedidas().TipoMedidas(("Largura", 600), ("Altura", 400)).TipoMedidas(("Largura", 200), ("Altura", 200));
        return b;
    }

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
        yield return VaoParede("VAO-PAS-RET", "Vetra Vão de Passagem Retangular", "Passagem sem folha com requadro, guarnições e verga opcionais.", true, FormaVao.Retangular)
            .Cobre("5.1 Vãos de passagem", "Passagem retangular").Construir();
        yield return VaoParede("VAO-PAS-ARC", "Vetra Vão de Passagem em Arco Pleno", "Passagem com arco semicircular.", true, FormaVao.ArcoPleno)
            .Cobre("Passagem em arco pleno").Construir();
        yield return VaoParede("VAO-PAS-ABA", "Vetra Vão de Passagem em Arco Abatido", "Passagem com arco abatido.", true, FormaVao.ArcoAbatido)
            .Cobre("Passagem em arco abatido").Construir();
        yield return VaoParede("VAO-PAS-OGI", "Vetra Vão de Passagem Ogival", "Passagem com arco ogival (gótico).", true, FormaVao.Ogival)
            .Cobre("Passagem ogival").Construir();
        yield return VaoParede("VAO-PAR-RET", "Vetra Vão de Janela Retangular", "Vão elevado na parede com requadro, verga e contraverga.", false, FormaVao.Retangular)
            .Cobre("5.2 Vãos de janela", "Vão de janela retangular", "5.6 Verga e contraverga", "Verga sobre o vão (transpasse paramétrico)",
                "Contraverga sob o vão").Construir();
        yield return VaoParede("VAO-PAR-ARC", "Vetra Vão de Janela em Arco", "Vão elevado com arco pleno.", false, FormaVao.ArcoPleno)
            .Cobre("Vão de janela em arco").Construir();
        yield return VaoParede("VAO-PAR-RED", "Vetra Vão Circular (Óculo)", "Vão circular na parede (óculo).", false, FormaVao.Oculo)
            .Cobre("Óculo (vão circular)").Construir();
        yield return Nicho(false).Cobre("5.3 Nichos").Construir();
        yield return Nicho(true).Construir();
        yield return PassaPrato().Cobre("5.4 Vãos de serviço e instalações").Construir();
        yield return Grelha().Construir();
        yield return Duto().Construir();
        yield return Tubulacao().Construir();
        yield return VaoFace(false).Cobre("5.5 Vãos em laje, forro e telhado", "Shaft vertical multipavimento (comando Vetra › Shaft)").Construir();
        yield return VaoFace(true).Construir();
    }
}
