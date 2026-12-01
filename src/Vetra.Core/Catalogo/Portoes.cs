using Vetra.Core.Construcao;
using Vetra.Core.Modelo;
using static Vetra.Core.Construcao.Pecas;
using static Vetra.Core.Expressoes.Expressao;

namespace Vetra.Core.Catalogo;

/// <summary>
/// Portões de design (versão 1.3): brise, vidro, lanças, arqueado, madeira, porteira, chapa perfurada, misto,
/// ripas horizontais, alambrado, correr suspenso, telescópico e pivô central.
/// </summary>
public static class Portoes
{
    private const string Z0 = Receita.OrigemZ;
    private const string X0 = Receita.OrigemX;

    private const string Res = UsosImovel.Residencial, Com = UsosImovel.Comercial, Ind = UsosImovel.Industrial, Ins = UsosImovel.Institucional,
        Edu = UsosImovel.Educacional, His = UsosImovel.Historico, Corp = UsosImovel.Corporativo;

    private static EstiloForma Folha(string mat, bool oculta, string? vis = null) => Est(SubcategoriaVetra.Folha, mat, vis, oculta);

    // ------------------------------------------------------------------ desenhos de preenchimento

    private static void Brise(ReceitaBuilder b, string nome, RetXZ ri, string y0, string y1, bool oculta)
    {
        var dz = b.Dist(ri.Z0, ri.Z1);
        for (var i = 1; i <= 30; i++)
        {
            var z = b.Z(ri.Z0, Sub(Canonica($"({dz}) * {i} / (Laminas_Portao + 1)"), "(Lamina_Inclinacao + Lamina_Espessura) / 2"));
            var zi = b.Z(z, "Lamina_Inclinacao");
            // lâmina inclinada: perfil em paralelogramo no plano YZ, extrudado ao longo de X
            var perfil = Contorno.Poligono((y0, z), (y1, zi), (y1, b.Z(zi, "Lamina_Espessura")), (y0, b.Z(z, "Lamina_Espessura")));
            b.Extrusao($"{nome} lâmina {i}", Eixo.X, ri.X0, ri.X1, perfil, Folha("Material_Folha", oculta, $"Laminas_Portao > {i - 1}"));
        }
    }

    private static void VidroTravessa(ReceitaBuilder b, string nome, RetXZ ri, string y0, string y1, bool oculta)
    {
        var zm = b.Meio(Eixo.Z, ri.Z0, ri.Z1);
        var zt0 = b.Z(zm, "-Quadro_Perfil / 2");
        var zt1 = b.Z(zm, "Quadro_Perfil / 2");
        b.Caixa($"{nome} travessa", Eixo.Y, (ri.X0, ri.X1), (y0, y1), (zt0, zt1), Folha("Material_Folha", oculta));
        var yv0 = b.Y(y0, "(Quadro_Profundidade - Vidro_Espessura) / 2");
        var yv1 = b.Y(yv0, "Vidro_Espessura");
        b.Caixa($"{nome} vidro inferior", Eixo.Y, (ri.X0, ri.X1), (yv0, yv1), (ri.Z0, zt0), Est(SubcategoriaVetra.Vidro, "Material_Vidro", null, oculta));
        b.Caixa($"{nome} vidro superior", Eixo.Y, (ri.X0, ri.X1), (yv0, yv1), (zt1, ri.Z1), Est(SubcategoriaVetra.Vidro, "Material_Vidro", null, oculta));
    }

    private static void Lancas(ReceitaBuilder b, string nome, RetXZ ri, string y0, string y1, bool oculta)
    {
        var d = b.Dist(ri.X0, ri.X1);
        var ztopo = b.Z(ri.Z1, "Quadro_Perfil");
        var zponta = b.Z(ztopo, "Lanca_Altura");
        for (var i = 1; i <= 20; i++)
        {
            var vis = $"Barras_Lanca > {i - 1}";
            var x = b.X(ri.X0, Sub(Canonica($"({d}) * {i} / (Barras_Lanca + 1)"), "Barra_Largura / 2"));
            var x1 = b.X(x, "Barra_Largura");
            b.Caixa($"{nome} barra {i}", Eixo.Y, (x, x1), (y0, y1), (ri.Z0, ztopo), Est(SubcategoriaVetra.Acessorio, "Material_Folha", vis, oculta));
            var xc = b.X(x, "Barra_Largura / 2");
            b.Extrusao($"{nome} lança {i}", Eixo.Y, y0, y1,
                Contorno.Poligono((b.X(xc, "-Lanca_Largura / 2"), ztopo), (b.X(xc, "Lanca_Largura / 2"), ztopo), (xc, zponta)),
                Est(SubcategoriaVetra.Acessorio, "Material_Folha", vis, oculta));
        }
    }

    private static void Madeira(ReceitaBuilder b, string nome, RetXZ ri, string y0, string y1, bool oculta)
    {
        var d = b.Dist(ri.X0, ri.X1);
        for (var i = 1; i <= 16; i++)
        {
            var xa = i == 1 ? ri.X0 : b.X(ri.X0, Canonica($"({d}) * {i - 1} / Tabuas"));
            var xb = b.X(ri.X0, Canonica($"({d}) * {i} / Tabuas - Friso_Largura"));
            b.Caixa($"{nome} tábua {i}", Eixo.Y, (xa, xb), (y0, y1), (ri.Z0, ri.Z1), Folha("Material_Folha", oculta, $"Tabuas > {i - 1}"));
        }
        // travessas e mão-francesa (diagonal) na face interna
        var yt0 = b.Y(y0, "-Travessa_Espessura");
        var za = b.Fracao(Eixo.Z, ri.Z0, ri.Z1, 1, 6);
        var zb = b.Fracao(Eixo.Z, ri.Z0, ri.Z1, 5, 6);
        var est = Folha("Material_Folha", oculta);
        b.Caixa($"{nome} travessa inferior", Eixo.Y, (ri.X0, ri.X1), (yt0, y0), (b.Z(za, "-Travessa_Largura / 2"), b.Z(za, "Travessa_Largura / 2")), est);
        b.Caixa($"{nome} travessa superior", Eixo.Y, (ri.X0, ri.X1), (yt0, y0), (b.Z(zb, "-Travessa_Largura / 2"), b.Z(zb, "Travessa_Largura / 2")), est);
        var z1 = b.Z(za, "Travessa_Largura / 2");
        var z2 = b.Z(zb, "-Travessa_Largura / 2");
        b.Extrusao($"{nome} mão-francesa", Eixo.Y, yt0, y0,
            Contorno.Poligono((ri.X0, z1), (b.X(ri.X0, "Travessa_Largura"), z1), (ri.X1, z2), (b.X(ri.X1, "-Travessa_Largura"), z2)), est);
    }

    private static void Porteira(ReceitaBuilder b, string nome, RetXZ ri, string y0, string y1, bool oculta)
    {
        var dz = b.Dist(ri.Z0, ri.Z1);
        var est = Folha("Material_Folha", oculta);
        for (var i = 1; i <= 8; i++)
        {
            var z = b.Z(ri.Z0, Sub(Canonica($"({dz}) * {i} / (Tubos + 1)"), "Quadro_Perfil / 2"));
            b.Caixa($"{nome} tubo {i}", Eixo.Y, (ri.X0, ri.X1), (y0, y1), (z, b.Z(z, "Quadro_Perfil")), Folha("Material_Folha", oculta, $"Tubos > {i - 1}"));
        }
        b.Extrusao($"{nome} diagonal", Eixo.Y, y0, y1,
            Contorno.Poligono((ri.X0, ri.Z0), (b.X(ri.X0, "Quadro_Perfil"), ri.Z0), (ri.X1, b.Z(ri.Z1, "-Quadro_Perfil")), (b.X(ri.X1, "-Quadro_Perfil"), ri.Z1)), est);
    }

    private static void Chapa(ReceitaBuilder b, string nome, RetXZ ri, string y0, string y1, bool oculta)
    {
        var yc0 = b.Y(y0, "(Quadro_Profundidade - Chapa_Espessura) / 2");
        b.CaixaXZ($"{nome} chapa", ri, yc0, b.Y(yc0, "Chapa_Espessura"), Est(SubcategoriaVetra.Painel, "Material_Chapa", null, oculta));
        var zm = b.Meio(Eixo.Z, ri.Z0, ri.Z1);
        b.Caixa($"{nome} travessa", Eixo.Y, (ri.X0, ri.X1), (y0, y1), (b.Z(zm, "-Quadro_Perfil / 2"), b.Z(zm, "Quadro_Perfil / 2")), Folha("Material_Folha", oculta));
    }

    private static void Misto(ReceitaBuilder b, string nome, RetXZ ri, string y0, string y1, bool oculta)
    {
        var zd = b.Fracao(Eixo.Z, ri.Z0, ri.Z1, 1, 3);
        var zd1 = b.Z(zd, "Quadro_Perfil");
        var yc0 = b.Y(y0, "(Quadro_Profundidade - Chapa_Espessura) / 2");
        b.Caixa($"{nome} chapa inferior", Eixo.Y, (ri.X0, ri.X1), (yc0, b.Y(yc0, "Chapa_Espessura")), (ri.Z0, zd), Est(SubcategoriaVetra.Painel, "Material_Chapa", null, oculta));
        b.Caixa($"{nome} travessa", Eixo.Y, (ri.X0, ri.X1), (y0, y1), (zd, zd1), Folha("Material_Folha", oculta));
        b.Barras($"{nome} barra", new RetXZ(ri.X0, ri.X1, zd1, ri.Z1), y0, y1, "Barras", 40, "Barra_Largura", "Material_Folha", null, oculta);
    }

    private static void RipasHorizontais(ReceitaBuilder b, string nome, RetXZ ri, string y0, string y1, bool oculta) =>
        b.Laminas($"{nome} ripa", ri, y0, y1, "Ripas_Horizontais", 20, "Ripa_Altura", "Material_Folha", null, SubcategoriaVetra.Folha, oculta);

    private static void Alambrado(ReceitaBuilder b, string nome, RetXZ ri, string y0, string y1, bool oculta)
    {
        var yc0 = b.Y(y0, "(Quadro_Profundidade - Chapa_Espessura) / 2");
        b.CaixaXZ($"{nome} tela", ri, yc0, b.Y(yc0, "Chapa_Espessura"), Est(SubcategoriaVetra.Acessorio, "Material_Tela", null, oculta));
        var zm = b.Meio(Eixo.Z, ri.Z0, ri.Z1);
        b.Caixa($"{nome} travessa", Eixo.Y, (ri.X0, ri.X1), (y0, y1), (b.Z(zm, "-Quadro_Perfil / 2"), b.Z(zm, "Quadro_Perfil / 2")), Folha("Material_Folha", oculta));
    }

    // ------------------------------------------------------------------ portão arqueado

    /// <summary>Portão de duas folhas com topo em arco: as barras acompanham o arco (alturas por fórmula com raiz quadrada).</summary>
    internal static ReceitaBuilder Arqueado()
    {
        var b = Portas.Base("POR-PTD-ARC", "Vetra Portão Arqueado 2 Folhas", "Portões",
            "Portão de giro de duas folhas com topo em arco: a travessa superior é curva e as barras sobem até ela.", ModeloFamilia.Porta, 3000, 1800);
        Portas.ParametrosPortao(b, false, false);
        b.Inteiro("Barras_Folha", 10, 2, 20, "Barras em cada folha.", coluna: true).Comprimento("Barra_Largura", 25, grupo: GrupoParametro.Construcao)
         .Comprimento("Flecha", 400, coluna: true, descricao: "Altura do arco acima da altura dos montantes laterais.")
         .Comprimento("Raio_Topo", 0, "(Largura ^ 2 / 4 + Flecha ^ 2) / (2 * Flecha)", GrupoParametro.Interno)
         .Padrao("Dobradicas", 1);
        b.Meta("Giro", 2, "arqueado", "arco", "clássico", "barras");
        var xe = b.X("-Largura / 2");
        var xd = b.X("Largura / 2");
        var z0 = b.Z("Folga_Piso");
        var z1 = b.Z("Altura");
        var zc = b.Z("Altura + Flecha - Raio_Topo");
        var yq0 = b.Y("-Quadro_Profundidade / 2");
        var yq1 = b.Y("Quadro_Profundidade / 2");
        var est = Est(SubcategoriaVetra.Folha, "Material_Folha", null, true);
        var ztopo = b.Z("Altura + Flecha");
        foreach (var (lado, sinal) in new[] { ("esquerda", "-"), ("direita", "") })
        {
            var xa = sinal == "-" ? b.X(xe, "Folga") : b.X("Folga / 2");
            var xb = sinal == "-" ? b.X("-Folga / 2") : b.X(xd, "-Folga");
            var nomeF = $"Folha {lado}";
            // montantes e travessa inferior
            b.Caixa($"{nomeF} montante externo", Eixo.Y, sinal == "-" ? (xa, b.X(xa, "Quadro_Perfil")) : (b.X(xb, "-Quadro_Perfil"), xb), (yq0, yq1),
                (z0, sinal == "-" ? z1 : z1), est);
            b.Caixa($"{nomeF} montante central", Eixo.Y, sinal == "-" ? (b.X(xb, "-Quadro_Perfil"), xb) : (xa, b.X(xa, "Quadro_Perfil")), (yq0, yq1),
                (z0, b.Z(ztopo, "-Quadro_Perfil")), est);
            b.Caixa($"{nomeF} travessa inferior", Eixo.Y, (xa, xb), (yq0, yq1), (z0, b.Z(z0, "Quadro_Perfil")), est);
            // travessa curva (meio arco): arco externo do lado até o centro e arco interno de volta
            var xm = sinal == "-" ? xb : xa;
            var xl = sinal == "-" ? xa : xb;
            var zl = z1;
            var xli = b.X(Canonica($"{sinal}sqrt((Raio_Topo - Quadro_Perfil) ^ 2 - (Raio_Topo - Flecha) ^ 2)"));
            var arco = Contorno.Em(xl, zl);
            var topoExt = b.Z(Canonica($"Altura + Flecha - Raio_Topo + sqrt(Raio_Topo ^ 2 - ({b.Abs(xm)}) ^ 2)"));
            var topoInt = b.Z(Canonica($"Altura + Flecha - Raio_Topo + sqrt((Raio_Topo - Quadro_Perfil) ^ 2 - ({b.Abs(xm)}) ^ 2)"));
            b.ArcoPeloCentro(arco, new Vertice(xl, zl), new Vertice(xm, topoExt), new Vertice(X0, zc), "Raio_Topo");
            arco.Linha(xm, topoInt);
            b.ArcoPeloCentro(arco, new Vertice(xm, topoInt), new Vertice(xli, zl), new Vertice(X0, zc), "Raio_Topo - Quadro_Perfil");
            b.Extrusao($"{nomeF} travessa em arco", Eixo.Y, yq0, yq1, arco.Fechar(), est);
            // barras até o arco interno
            var x0b = sinal == "-" ? b.X(xa, "Quadro_Perfil") : b.X(xa, "Quadro_Perfil");
            var x1b = sinal == "-" ? b.X(xb, "-Quadro_Perfil") : b.X(xb, "-Quadro_Perfil");
            var d = b.Dist(x0b, x1b);
            for (var i = 1; i <= 20; i++)
            {
                var x = b.X(x0b, Sub(Canonica($"({d}) * {i} / (Barras_Folha + 1)"), "Barra_Largura / 2"));
                var xc = Canonica($"({b.Abs(x)}) + Barra_Largura / 2");
                var zbarra = b.Z(Canonica($"Altura + Flecha - Raio_Topo + sqrt((Raio_Topo - Quadro_Perfil) ^ 2 - ({xc}) ^ 2)"));
                b.Caixa($"{nomeF} barra {i}", Eixo.Y, (x, b.X(x, "Barra_Largura")), (yq0, yq1), (b.Z(z0, "Quadro_Perfil"), zbarra),
                    Est(SubcategoriaVetra.Acessorio, "Material_Folha", $"Barras_Folha > {i - 1}", true));
            }
            var r = new RetXZ(xa, xb, z0, z1);
            var dob = sinal == "-" ? Dobradica.Esquerda : Dobradica.Direita;
            Portas.Ferragens(b, nomeF, r, yq0, yq1, dob, true, null, true);
            var (xh, xt) = dob == Dobradica.Esquerda ? (xa, xb) : (xb, xa);
            b.SimboloGiroPlanta($"Giro {nomeF}", xh, xt, yq0, true, null);
            b.SimboloAbertura($"Abertura {nomeF}", r, TipoFolha.Giro, dob, null);
        }
        Portas.Muro(b, xe, xd, z1);
        b.TipoMedidas().TipoMedidas(("Largura", 3600)).TipoMedidas(("Largura", 2400), ("Flecha", 300));
        return b;
    }

    // ------------------------------------------------------------------ catálogo

    public static IEnumerable<Receita> Todas()
    {
        yield return Portas.Portao("POR-PTD-BRI", "Vetra Portão de Correr Brise", "Portão de correr com lâminas inclinadas (brise): ventila e dá privacidade.",
                Portas.TipoPortao.Correr, ajustes: b => b.Inteiro("Laminas_Portao", 16, 2, 30, "Quantidade de lâminas.", coluna: true)
                    .Comprimento("Lamina_Inclinacao", 40, grupo: GrupoParametro.Construcao, descricao: "Quanto a lâmina sobe ao atravessar o portão.")
                    .Comprimento("Lamina_Espessura", 15, grupo: GrupoParametro.Construcao).PadraoTexto("Material_Folha", "Alumínio pintado"),
                desenho: Brise)
            .Meta("Correr", 1, "brise", "lâminas inclinadas", "privacidade", "moderno").Usos(Res, Com, Corp)
            .Cobre("1.21 Portões de design", "Portão de correr brise (lâminas inclinadas)").Construir();
        yield return Portas.Portao("POR-PTD-VID", "Vetra Portão de Vidro com Quadro de Alumínio", "Portão de giro de duas folhas com vidro temperado em quadro de alumínio e travessa central.",
                Portas.TipoPortao.Giro2, ajustes: b => b.Padrao("Quadro_Perfil", 70).PadraoTexto("Material_Folha", "Alumínio anodizado"),
                desenho: VidroTravessa)
            .Meta("Giro", 2, "vidro", "alumínio", "transparente").Usos(Res, Com, Corp).Cobre("Portão de vidro com quadro de alumínio").Construir();
        yield return Portas.Portao("POR-PTD-LAN", "Vetra Portão de Barras com Lanças", "Portão de giro de duas folhas com barras terminadas em lanças decorativas.",
                Portas.TipoPortao.Giro2, ajustes: b => b.Inteiro("Barras_Lanca", 10, 2, 20, "Barras com lança em cada folha.", coluna: true)
                    .Comprimento("Barra_Largura", 20, grupo: GrupoParametro.Construcao).Comprimento("Lanca_Altura", 120, grupo: GrupoParametro.Construcao)
                    .Comprimento("Lanca_Largura", 50, grupo: GrupoParametro.Construcao).PadraoTexto("Material_Folha", "Ferro pintado"),
                desenho: Lancas)
            .Meta("Giro", 2, "lanças", "ponteiras", "clássico", "ferro").Usos(Res, Ins, His).Cobre("Portão de barras com lanças").Construir();
        yield return Arqueado().Usos(Res, His, Ins).Cobre("Portão arqueado (topo em arco)").Construir();
        yield return Portas.Portao("POR-PTD-MAD", "Vetra Portão de Madeira com Mão-Francesa", "Portão de giro de duas folhas de tábuas de madeira com travessas e mão-francesa.",
                Portas.TipoPortao.Giro2, ajustes: b => b.Inteiro("Tabuas", 10, 2, 16, "Tábuas por folha.", coluna: true)
                    .Comprimento("Travessa_Largura", 120, grupo: GrupoParametro.Construcao).Comprimento("Travessa_Espessura", 30, grupo: GrupoParametro.Construcao)
                    .Padrao("Quadro_Perfil", 20).Padrao("Friso_Largura", 8).PadraoTexto("Material_Folha", "Madeira").PadraoTexto("Material_Ferragem", "Ferro preto"),
                desenho: Madeira)
            .Meta("Giro", 2, "madeira", "rústico", "fazenda", "mão-francesa").Usos(Res, His).Cobre("Portão de madeira com mão-francesa").Construir();
        yield return Portas.Portao("POR-PTD-FAZ", "Vetra Porteira Tubular", "Porteira de fazenda de uma folha com tubos horizontais e diagonal.",
                Portas.TipoPortao.Giro1, ajustes: b => b.Inteiro("Tubos", 5, 2, 8, "Tubos horizontais.", coluna: true).Padrao("Largura", 3000).Padrao("Altura", 1500)
                    .Padrao("Quadro_Perfil", 50).Padrao("Folga_Piso", 150).PadraoTexto("Material_Folha", "Aço galvanizado"),
                desenho: Porteira)
            .Retipar(new[] { ("Largura", 2400.0) }, new[] { ("Largura", 4000.0) })
            .Meta("Giro", 1, "porteira", "fazenda", "rural", "tubular").Usos(Res, Ind).Cobre("Porteira tubular (rural)").Construir();
        yield return Portas.Portao("POR-PTD-PER", "Vetra Portão de Chapa Perfurada", "Portão de correr com chapa perfurada (ou expandida) e travessa central.",
                Portas.TipoPortao.Correr, ajustes: b => b.Comprimento("Chapa_Espessura", 3, grupo: GrupoParametro.Construcao).Material("Material_Chapa", "Chapa perfurada"),
                desenho: Chapa)
            .Meta("Correr", 1, "chapa perfurada", "expandida", "contemporâneo").Usos(Res, Com, Ind, Corp).Cobre("Portão de chapa perfurada").Construir();
        yield return Portas.Portao("POR-PTD-MIX", "Vetra Portão Misto Chapa e Barras", "Portão de giro de duas folhas com chapa na parte de baixo e barras em cima.",
                Portas.TipoPortao.Giro2, ajustes: b => b.Comprimento("Chapa_Espessura", 3, grupo: GrupoParametro.Construcao).Material("Material_Chapa", "Chapa de aço pintada")
                    .Inteiro("Barras", 12, 2, 40, "Barras da parte superior.", coluna: true).Comprimento("Barra_Largura", 20, grupo: GrupoParametro.Construcao),
                desenho: Misto)
            .Meta("Giro", 2, "misto", "chapa e barras", "meio a meio").Usos(Res, Com, Ins).Cobre("Portão misto (chapa embaixo, barras em cima)").Construir();
        yield return Portas.Portao("POR-PTD-RIH", "Vetra Portão de Ripas Horizontais", "Portão de correr com ripas horizontais espaçadas de madeira ou alumínio.",
                Portas.TipoPortao.Correr, ajustes: b => b.Inteiro("Ripas_Horizontais", 14, 2, 20, "Ripas horizontais.", coluna: true)
                    .Comprimento("Ripa_Altura", 90, grupo: GrupoParametro.Construcao).PadraoTexto("Material_Folha", "Madeira").Padrao("Quadro_Perfil", 40),
                desenho: RipasHorizontais)
            .Meta("Correr", 1, "ripado horizontal", "madeira", "moderno").Usos(Res, Com, Corp).Cobre("Portão de ripas horizontais").Construir();
        yield return Portas.Portao("POR-PTD-ALA", "Vetra Portão de Alambrado", "Portão de giro de uma folha com tela de arame (alambrado) para quadras e áreas esportivas.",
                Portas.TipoPortao.Giro1, ajustes: b => b.Comprimento("Chapa_Espessura", 3, grupo: GrupoParametro.Construcao).Material("Material_Tela", "Tela de arame galvanizado")
                    .Padrao("Largura", 1200).Padrao("Altura", 2400).Padrao("Quadro_Perfil", 40).PadraoTexto("Material_Folha", "Aço galvanizado"),
                desenho: Alambrado)
            .Meta("Giro", 1, "alambrado", "tela", "quadra", "esportes").Usos(Edu, Ins, Res, Com).Cobre("Portão de alambrado (tela)").Construir();
        yield return Portas.Portao("POR-PTD-SUS", "Vetra Portão de Correr Suspenso", "Portão de correr pendurado em trilho superior, sem trilho no piso.",
                Portas.TipoPortao.CorrerSuspenso)
            .Usos(Res, Com, Ind).Cobre("Portão de correr suspenso (trilho superior)").Construir();
        yield return Portas.Portao("POR-PTD-TEL", "Vetra Portão Telescópico 2 Folhas", "Duas folhas em trilhos paralelos que correm para o mesmo lado (pouco espaço lateral).",
                Portas.TipoPortao.Telescopico, ajustes: b => b.Padrao("Largura", 4000))
            .Usos(Res, Com, Ind).Cobre("Portão telescópico (2 folhas no mesmo sentido)").Construir();
        yield return Portas.Portao("POR-PTD-PCE", "Vetra Portão Pivotante de Eixo Central", "Folha única que gira em torno de um pivô central (portão pivotante contemporâneo).",
                Portas.TipoPortao.PivoCentral, ajustes: b => b.Padrao("Largura", 1600).Padrao("Altura", 2400).Padrao("Tipo_Preenchimento", 5))
            .Usos(Res, Corp).Cobre("Portão pivotante de eixo central").Construir();
    }
}
