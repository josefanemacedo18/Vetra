using Vetra.Core.Construcao;
using Vetra.Core.Modelo;
using static Vetra.Core.Construcao.Pecas;
using static Vetra.Core.Expressoes.Expressao;

namespace Vetra.Core.Catalogo;

/// <summary>Receitas de portas. Eixos: X ao longo da parede, Y através da parede (+Y = face externa), Z vertical a partir do piso.</summary>
public static class Portas
{
    private const string Z0 = Receita.OrigemZ;
    private const string X0 = Receita.OrigemX;

    // ================================================================== base comum

    internal static ReceitaBuilder Base(string id, string nome, string grupo, string descricao, ModeloFamilia modelo = ModeloFamilia.Porta,
        double largura = 800, double altura = 2100)
    {
        var cortina = modelo == ModeloFamilia.PortaCortina;
        var b = new ReceitaBuilder(id, nome, CategoriaVetra.Porta, modelo, grupo, descricao);
        b.Comprimento("Largura", largura, embutido: Embutido.Largura, coluna: !cortina, min: 300, max: 12000, instancia: cortina,
             descricao: cortina ? "Largura do painel (definida pela grade da parede cortina)." : "Largura do vão (abertura na parede).")
         .Comprimento("Altura", altura, embutido: Embutido.Altura, coluna: !cortina, min: 600, max: 7000, instancia: cortina,
             descricao: cortina ? "Altura do painel (definida pela grade da parede cortina)." : "Altura do vão a partir do piso.")
         .Comprimento("Batente_Face", 40, grupo: GrupoParametro.Construcao, min: 5, descricao: "Largura aparente do batente/marco.")
         .Comprimento("Batente_Prof", 140, grupo: GrupoParametro.Construcao, min: 20, descricao: "Profundidade do batente (normalmente a espessura da parede).")
         .Comprimento("Folha_Espessura", 35, grupo: GrupoParametro.Construcao, min: 6)
         .Comprimento("Folha_Recuo", 5, grupo: GrupoParametro.Construcao, min: 1, descricao: "Distância da face do batente à face da folha.")
         .Comprimento("Folga", 3, grupo: GrupoParametro.Construcao, min: 1)
         .Comprimento("Folga_Piso", 8, grupo: GrupoParametro.Construcao, min: 1)
         .Comprimento("Vidro_Espessura", 6, grupo: GrupoParametro.Construcao, min: 3)
         .Comprimento("Caixilho_Perfil", 40, grupo: GrupoParametro.Construcao, min: 10, descricao: "Perfil de caixilhos de vidro (bandeira basculante).")
         .SimNao("Soleira", false)
         .Comprimento("Soleira_Espessura", 20, grupo: GrupoParametro.Construcao)
         .SimNao("Guarnicao", !cortina, "Guarnições (alizares) nas duas faces.")
         .Comprimento("Guarnicao_Largura", 70, grupo: GrupoParametro.Construcao)
         .Comprimento("Guarnicao_Espessura", 10, grupo: GrupoParametro.Construcao)
         .SimNao("Bandeira", false, "Bandeira acima da folha.")
         .Comprimento("Bandeira_Altura", 400, grupo: GrupoParametro.Construcao)
         .SimNao("Bandeira_Basculante", false, "Bandeira com caixilho basculante (senão, vidro fixo).")
         // folhas
         .Inteiro("Tipo_Folha", 1, 1, 9, "1 lisa, 2 com visor, 3 veneziada, 4 de vidro, 5 almofadada, 6 palheta, 7 lambril, 8 ripada, 9 meio vidro.", coluna: true)
         .Inteiro("Reguas_Folha", 8, 2, 12, "Quantidade de réguas das folhas lambril (horizontais) e ripada (verticais).")
         .Comprimento("Friso_Largura", 4, grupo: GrupoParametro.Construcao, descricao: "Friso entre as réguas do lambril e da ripada.")
         .Comprimento("Montante_Folha", 100, grupo: GrupoParametro.Construcao, descricao: "Montantes/travessas da folha de vidro ou veneziada.")
         .Inteiro("Laminas_Folha", 12, 1, 15, "Quantidade de lâminas da folha veneziada.")
         .Comprimento("Lamina_Espessura", 15, grupo: GrupoParametro.Construcao)
         .Comprimento("Visor_Largura", 150, grupo: GrupoParametro.Construcao)
         .Comprimento("Visor_Altura", 600, grupo: GrupoParametro.Construcao)
         .Comprimento("Visor_Base", 1100, grupo: GrupoParametro.Construcao, descricao: "Altura da base do visor a partir do piso.")
         .Comprimento("Almofada_Margem", 120, grupo: GrupoParametro.Construcao)
         .Comprimento("Almofada_Espessura", 8, grupo: GrupoParametro.Construcao)
         // ferragens
         .SimNao("Fechadura", true, "Maçanetas/puxadores.")
         .SimNao("Dobradicas", true)
         .SimNao("Antipanico", false, "Barra antipânico na face de empurrar.")
         .SimNao("Mola_Aerea", false, "Mola aérea (fecha-porta).")
         .Comprimento("Macaneta_Altura", 1000, grupo: GrupoParametro.Construcao)
         .Comprimento("Puxador_Recuo", 60, grupo: GrupoParametro.Construcao)
         .Comprimento("Puxador_Comprimento", 120, grupo: GrupoParametro.Construcao)
         .Comprimento("Puxador_Secao", 20, grupo: GrupoParametro.Construcao)
         .Comprimento("Puxador_Projecao", 60, grupo: GrupoParametro.Construcao)
         .Comprimento("Dobradica_Largura", 30, grupo: GrupoParametro.Construcao)
         .Comprimento("Dobradica_Altura", 100, grupo: GrupoParametro.Construcao)
         .Comprimento("Dobradica_Projecao", 10, grupo: GrupoParametro.Construcao)
         .Comprimento("Mola_Comprimento", 300, grupo: GrupoParametro.Construcao)
         .Comprimento("Mola_Altura", 60, grupo: GrupoParametro.Construcao)
         .Comprimento("Mola_Profundidade", 50, grupo: GrupoParametro.Construcao)
         // proteção contra impacto (NBR 9050: revestimento resistente a impacto até 40 cm) e bate-maca
         .SimNao("Protecao_Impacto", false, "Chapa de proteção contra impacto (chute) nas duas faces da folha.")
         .Comprimento("Protecao_Altura", 400, grupo: GrupoParametro.Construcao, descricao: "Altura da chapa de proteção a partir do piso (NBR 9050: 40 cm).")
         .Comprimento("Protecao_Espessura", 2, grupo: GrupoParametro.Construcao)
         .SimNao("Bate_Maca", false, "Faixa horizontal de proteção (bate-maca / bate-carrinho) nas duas faces da folha.")
         .Comprimento("Bate_Maca_Altura", 850, grupo: GrupoParametro.Construcao, descricao: "Altura da base da faixa bate-maca a partir do piso.")
         .Comprimento("Bate_Maca_Largura", 200, grupo: GrupoParametro.Construcao)
         // materiais
         .Material("Material_Batente", "Madeira")
         .Material("Material_Folha", "Madeira")
         .Material("Material_Vidro", "Vidro")
         .Material("Material_Ferragem", "Aço inox")
         .Material("Material_Guarnicao", "Madeira")
         .Material("Material_Protecao", "Aço inox escovado")
         // dados
         .Inteiro("Resistencia_Fogo", 0, 0, 240, "Resistência ao fogo em minutos (porta corta-fogo: 30, 60, 90...).", grupo: GrupoParametro.Dados)
         .Inteiro("Isolamento_Acustico_Rw", 0, 0, 80, "Índice de redução sonora Rw (dB).", grupo: GrupoParametro.Dados)
         .Numero("Transmitancia_U", 0, "Transmitância térmica W/(m²·K).")
         .Texto("Uso", "Interna", "Interna, externa, técnica, emergência...")
         .Texto("Fabricante", "")
         .Texto("Modelo", "");
        b.DadosBim(Comuns.OmniPortas, Comuns.UniPortasInternas).ParametrosVerga(false, false);
        return b;
    }

    /// <summary>Restringe a variação de folhas às cinco básicas (portas com muitas folhas ficariam pesadas).</summary>
    internal static void FolhasBasicas(ReceitaBuilder b) =>
        b.Inteiro("Tipo_Folha", 1, 1, 5, "1 lisa, 2 com visor, 3 veneziada, 4 de vidro, 5 almofadada.", coluna: true);

    /// <summary>Planos principais do vão, batente e zona das folhas.</summary>
    internal sealed class Quadro
    {
        public required string XE, XD, XEi, XDi, ZT, ZTi, YA, YB, YF0, YF1, XL0, XL1, ZL0, ZL1, ZB0, ZBar0;
    }

    internal static Quadro Planos(ReceitaBuilder b)
    {
        var xe = b.X("-Largura / 2");
        var xd = b.X("Largura / 2");
        var zt = b.Z("Altura");
        var zti = b.Z(zt, "-Batente_Face");
        var ya = b.Y("-Batente_Prof / 2");
        var yf0 = b.Y(ya, "Folha_Recuo");
        var zb0 = b.Z(zti, "-Bandeira_Altura");
        return new Quadro
        {
            XE = xe, XD = xd,
            XEi = b.X(xe, "Batente_Face"), XDi = b.X(xd, "-Batente_Face"),
            ZT = zt, ZTi = zti,
            YA = ya, YB = b.Y(ya, "Batente_Prof"),
            YF0 = yf0, YF1 = b.Y(yf0, "Folha_Espessura"),
            XL0 = b.X(b.X(xe, "Batente_Face"), "Folga"),
            XL1 = b.X(b.X(xd, "-Batente_Face"), "-Folga"),
            ZL0 = b.Z("if(Soleira, Soleira_Espessura + Folga, Folga_Piso)"),
            ZL1 = b.Z("if(Bandeira, Altura - 2 * Batente_Face - Bandeira_Altura - Folga, Altura - Batente_Face - Folga)"),
            ZB0 = zb0,
            ZBar0 = b.Z(zb0, "-Batente_Face"),
        };
    }

    /// <summary>Batente em U, travessa e bandeira (fixa ou basculante), soleira e guarnições.</summary>
    internal static void Batente(ReceitaBuilder b, Quadro q, bool comBandeira = true, bool batedor = true)
    {
        b.Extrusao("Batente", Eixo.Y, q.YA, q.YB,
            Contorno.Poligono((q.XE, Z0), (q.XEi, Z0), (q.XEi, q.ZTi), (q.XDi, q.ZTi), (q.XDi, Z0), (q.XD, Z0), (q.XD, q.ZT), (q.XE, q.ZT)),
            Est(SubcategoriaVetra.Moldura, "Material_Batente"));
        // batedor: rebaixo de 12 mm onde a folha encosta ao fechar (atrás da face da folha)
        if (batedor) Batedor(b, q);
        if (comBandeira) Bandeira(b, q);
        b.CaixaXZ("Soleira", new RetXZ(q.XEi, q.XDi, Z0, b.Z("Soleira_Espessura")), q.YA, q.YB,
            Est(SubcategoriaVetra.Peitoril, "Material_Batente", "Soleira"));
        Guarnicoes(b, q.XEi, q.XDi, q.ZTi, q.YA, q.YB);
        b.Verga(q.XE, q.XD, q.ZT, q.YA, q.YB, null);
    }

    /// <summary>Batedor das portas de giro: rebaixo onde a folha encosta ao fechar.</summary>
    internal static void Batedor(ReceitaBuilder b, Quadro q)
    {
        var xb0 = b.X(q.XEi, "12mm");
        var xb1 = b.X(q.XDi, "-12mm");
        var zb = b.Z(q.ZTi, "-12mm");
        b.Extrusao("Batente batedor", Eixo.Y, q.YF1, b.Y(q.YF1, "15mm"),
            Contorno.Poligono((q.XEi, Z0), (xb0, Z0), (xb0, zb), (xb1, zb), (xb1, Z0), (q.XDi, Z0), (q.XDi, q.ZTi), (q.XEi, q.ZTi)),
            Est(SubcategoriaVetra.Moldura, "Material_Batente", "not(Bandeira)", fino: true));
    }

    internal static void Bandeira(ReceitaBuilder b, Quadro q)
    {
        b.CaixaXZ("Travessa da bandeira", new RetXZ(q.XEi, q.XDi, q.ZBar0, q.ZB0), q.YA, q.YB, Est(SubcategoriaVetra.Moldura, "Material_Batente", "Bandeira"));
        var rb = new RetXZ(q.XEi, q.XDi, q.ZB0, q.ZTi);
        b.Vidro("Vidro da bandeira", rb, q.YA, "Batente_Prof", "Vidro_Espessura", "Material_Vidro", "and(Bandeira, not(Bandeira_Basculante))");
        var rs = Interno(b, rb, "Folga");
        var visB = "and(Bandeira, Bandeira_Basculante)";
        var ri = b.AnelXZ("Caixilho da bandeira", rs, "Caixilho_Perfil", q.YF0, q.YF1, Est(SubcategoriaVetra.Folha, "Material_Batente", visB));
        b.Vidro("Vidro da bandeira basculante", ri, q.YF0, "Folha_Espessura", "Vidro_Espessura", "Material_Vidro", visB);
        b.SimboloAbertura("Abertura da bandeira", rs, TipoFolha.Basculante, Dobradica.Esquerda, visB);
    }

    internal static void Guarnicoes(ReceitaBuilder b, string xi0, string xi1, string zi, string ya, string yb)
    {
        var xg0 = b.X(xi0, "-Guarnicao_Largura");
        var xg1 = b.X(xi1, "Guarnicao_Largura");
        var zg = b.Z(zi, "Guarnicao_Largura");
        Contorno Perfil() => Contorno.Poligono((xg0, Z0), (xi0, Z0), (xi0, zi), (xi1, zi), (xi1, Z0), (xg1, Z0), (xg1, zg), (xg0, zg));
        var est = Est(SubcategoriaVetra.Guarnicao, "Material_Guarnicao", "Guarnicao");
        b.Extrusao("Guarnição face interna", Eixo.Y, b.Y(ya, "-Guarnicao_Espessura"), ya, Perfil(), est);
        b.Extrusao("Guarnição face externa", Eixo.Y, yb, b.Y(yb, "Guarnicao_Espessura"), Perfil(), est);
        // moldura: degrau de 6 mm junto ao vão (perfil de guarnição moldurada), nível de detalhe alto
        var xm0 = b.X(xi0, "-20mm");
        var xm1 = b.X(xi1, "20mm");
        var zm = b.Z(zi, "20mm");
        Contorno Moldura() => Contorno.Poligono((xm0, Z0), (xi0, Z0), (xi0, zi), (xi1, zi), (xi1, Z0), (xm1, Z0), (xm1, zm), (xm0, zm));
        var estM = Est(SubcategoriaVetra.Guarnicao, "Material_Guarnicao", "Guarnicao", fino: true);
        var yi = b.Y(ya, "-Guarnicao_Espessura");
        var ye = b.Y(yb, "Guarnicao_Espessura");
        b.Extrusao("Guarnição moldura interna", Eixo.Y, b.Y(yi, "-6mm"), yi, Moldura(), estM);
        b.Extrusao("Guarnição moldura externa", Eixo.Y, ye, b.Y(ye, "6mm"), Moldura(), estM);
    }

    // ================================================================== folha

    /// <summary>
    /// Folha com as variações lisa, visor, veneziada, vidro e almofadada e, quando <paramref name="extras"/>,
    /// palheta, lambril, ripada e meio vidro; inclui ferragens.
    /// </summary>
    internal static void Folha(ReceitaBuilder b, string nome, RetXZ r, string y0, string y1, Dobradica dob, bool ocultarPlanta,
        string? vis = null, bool dobradicas = true, bool extras = true, bool visor = true, bool protecao = true)
    {
        string? V(string c) => E(vis, c);
        var mat = "Material_Folha";
        b.CaixaXZ(nome, r, y0, y1, Est(SubcategoriaVetra.Folha, mat, V(visor ? "or(Tipo_Folha = 1, Tipo_Folha = 5)" : "or(Tipo_Folha = 1, Tipo_Folha = 2, Tipo_Folha = 5)"), ocultarPlanta));

        // visor
        if (visor)
        {
            var w = b.Dist(r.X0, r.X1);
            var xv0 = b.X(r.X0, Canonica($"({w}) / 2 - Visor_Largura / 2"));
            var rv = new RetXZ(xv0, b.X(xv0, "Visor_Largura"), b.Z("Visor_Base"), b.Z(b.Z("Visor_Base"), "Visor_Altura"));
            b.Extrusao(nome + " com visor", Eixo.Y, y0, y1, Contorno.Retangulo(r.X0, r.X1, r.Z0, r.Z1),
                Est(SubcategoriaVetra.Folha, mat, V("Tipo_Folha = 2"), ocultarPlanta), Contorno.Retangulo(rv.X0, rv.X1, rv.Z0, rv.Z1));
            b.Vidro(nome + " visor", rv, y0, "Folha_Espessura", "Vidro_Espessura", "Material_Vidro", V("Tipo_Folha = 2"), ocultarPlanta);
        }

        // quadro para vidro, veneziana e palheta
        var visQuadro = extras ? "or(Tipo_Folha = 3, Tipo_Folha = 4, Tipo_Folha = 6)" : "or(Tipo_Folha = 3, Tipo_Folha = 4)";
        var ri = b.AnelXZ(nome + " quadro", r, "Montante_Folha", y0, y1, Est(SubcategoriaVetra.Folha, mat, V(visQuadro), ocultarPlanta));
        b.Vidro(nome + " vidro", ri, y0, "Folha_Espessura", "Vidro_Espessura", "Material_Vidro", V("Tipo_Folha = 4"), ocultarPlanta, mat);
        b.Laminas(nome + " lâmina", ri, y0, y1, "Laminas_Folha", 15, "Lamina_Espessura", mat,
            V(extras ? "or(Tipo_Folha = 3, Tipo_Folha = 6)" : "Tipo_Folha = 3"), SubcategoriaVetra.Folha, ocultarPlanta);

        if (extras)
        {
            // lambril (réguas horizontais) e ripada (réguas verticais)
            var dz = b.Dist(r.Z0, r.Z1);
            var dx = b.Dist(r.X0, r.X1);
            for (var i = 1; i <= 12; i++)
            {
                var visR = $"Reguas_Folha > {i - 1}";
                var z0 = i == 1 ? r.Z0 : b.Z(r.Z0, Canonica($"({dz}) * {i - 1} / Reguas_Folha"));
                var z1 = b.Z(r.Z0, Canonica($"({dz}) * {i} / Reguas_Folha - Friso_Largura"));
                b.Caixa($"{nome} régua lambril {i}", Eixo.Y, (r.X0, r.X1), (y0, y1), (z0, z1),
                    Est(SubcategoriaVetra.Folha, mat, V($"and(Tipo_Folha = 7, {visR})"), ocultarPlanta));
                var x0 = i == 1 ? r.X0 : b.X(r.X0, Canonica($"({dx}) * {i - 1} / Reguas_Folha"));
                var x1 = b.X(r.X0, Canonica($"({dx}) * {i} / Reguas_Folha - Friso_Largura"));
                b.Caixa($"{nome} régua ripada {i}", Eixo.Y, (x0, x1), (y0, y1), (r.Z0, r.Z1),
                    Est(SubcategoriaVetra.Folha, mat, V($"and(Tipo_Folha = 8, {visR})"), ocultarPlanta));
            }
            // meio vidro: vidro na metade superior, painel cheio embaixo
            var zm2 = b.Meio(Eixo.Z, r.Z0, r.Z1);
            var rmv = new RetXZ(b.X(r.X0, "Montante_Folha"), b.X(r.X1, "-Montante_Folha"), b.Z(zm2, "Montante_Folha / 2"), b.Z(r.Z1, "-Montante_Folha"));
            b.Extrusao(nome + " meio vidro", Eixo.Y, y0, y1, Contorno.Retangulo(r.X0, r.X1, r.Z0, r.Z1),
                Est(SubcategoriaVetra.Folha, mat, V("Tipo_Folha = 9"), ocultarPlanta), Contorno.Retangulo(rmv.X0, rmv.X1, rmv.Z0, rmv.Z1));
            b.Vidro(nome + " meio vidro vidro", rmv, y0, "Folha_Espessura", "Vidro_Espessura", "Material_Vidro", V("Tipo_Folha = 9"), ocultarPlanta, mat);
        }

        // almofadas nas duas faces
        var xa0 = b.X(r.X0, "Almofada_Margem");
        var xa1 = b.X(r.X1, "-Almofada_Margem");
        var zm = b.Meio(Eixo.Z, r.Z0, r.Z1);
        var zInf = (b.Z(r.Z0, "Almofada_Margem"), b.Z(zm, "-Almofada_Margem / 2"));
        var zSup = (b.Z(zm, "Almofada_Margem / 2"), b.Z(r.Z1, "-Almofada_Margem"));
        var faces = new[] { (b.Y(y0, "-Almofada_Espessura"), y0), (y1, b.Y(y1, "Almofada_Espessura")) };
        var k = 0;
        foreach (var (ya, yb) in faces)
        {
            k++;
            b.Caixa($"{nome} almofada inferior {k}", Eixo.Y, (xa0, xa1), (ya, yb), zInf, Est(SubcategoriaVetra.Folha, mat, V("Tipo_Folha = 5"), ocultarPlanta));
            b.Caixa($"{nome} almofada superior {k}", Eixo.Y, (xa0, xa1), (ya, yb), zSup, Est(SubcategoriaVetra.Folha, mat, V("Tipo_Folha = 5"), ocultarPlanta));
        }

        if (protecao) Protecoes(b, nome, r, y0, y1, ocultarPlanta, vis);
        Ferragens(b, nome, r, y0, y1, dob, ocultarPlanta, vis, dobradicas);
    }

    /// <summary>Chapa de proteção (chute, NBR 9050) e faixa bate-maca nas duas faces da folha.</summary>
    internal static void Protecoes(ReceitaBuilder b, string nome, RetXZ r, string y0, string y1, bool ocultarPlanta, string? vis)
    {
        var faces = new[] { ("interna", b.Y(y0, "-Protecao_Espessura"), y0), ("externa", y1, b.Y(y1, "Protecao_Espessura")) };
        var zp = b.Z("Protecao_Altura");
        var zb0 = b.Z("Bate_Maca_Altura");
        var zb1 = b.Z(zb0, "Bate_Maca_Largura");
        foreach (var (lado, ya, yb) in faces)
        {
            b.Caixa($"{nome} proteção {lado}", Eixo.Y, (r.X0, r.X1), (ya, yb), (r.Z0, zp),
                Est(SubcategoriaVetra.Acessorio, "Material_Protecao", E(vis, "Protecao_Impacto"), ocultarPlanta, true));
            b.Caixa($"{nome} bate-maca {lado}", Eixo.Y, (r.X0, r.X1), (ya, yb), (zb0, zb1),
                Est(SubcategoriaVetra.Acessorio, "Material_Protecao", E(vis, "Bate_Maca"), ocultarPlanta, true));
        }
    }

    internal static void Ferragens(ReceitaBuilder b, string nome, RetXZ r, string y0, string y1, Dobradica dob, bool ocultarPlanta, string? vis, bool dobradicas)
    {
        string? V(string c) => E(vis, c);
        Construcao.Ferragens.GarantirParametros(b);
        // lado da fechadura é o oposto da dobradiça; a maçaneta fica a 60 mm da borda (broca padrão) e aponta para o centro
        var (xLk, dentro) = dob == Dobradica.Esquerda ? (r.X1, -1) : (r.X0, 1);
        var xEixo = b.X(xLk, Construcao.Ferragens.Mm(dentro * 60));
        var za = b.Z("Macaneta_Altura");
        Construcao.Ferragens.Macaneta(b, nome + " maçaneta interna", xEixo, dentro, za, y0, -1, V("Fechadura"), ocultarPlanta);
        Construcao.Ferragens.Macaneta(b, nome + " maçaneta externa", xEixo, dentro, za, y1, 1, V("Fechadura"), ocultarPlanta);
        Construcao.Ferragens.BarraAntipanico(b, nome + " barra antipânico", b.X(r.X0, "40mm"), b.X(r.X1, "-40mm"), za, y1, 1, V("Antipanico"), ocultarPlanta);

        var (xh, dentroH) = dob == Dobradica.Esquerda ? (r.X0, 1) : (r.X1, -1);
        Construcao.Ferragens.MolaAerea(b, nome + " mola aérea", xh, dentroH, r.Z1, y0, -1, V("Mola_Aerea"), ocultarPlanta);

        if (!dobradicas) return;
        // três dobradiças: 250 mm da base, 200 mm do topo e no meio
        var z1 = b.Z(r.Z0, "300mm");
        var z3 = b.Z(r.Z1, "-250mm");
        var z2 = b.Meio(Eixo.Z, z1, z3);
        var i = 0;
        foreach (var zc in new[] { z1, z2, z3 })
            Construcao.Ferragens.Dobradica(b, $"{nome} dobradiça {++i}", xh, y0, zc, V("Dobradicas"), ocultarPlanta);
    }

    // ================================================================== porta de giro (1 a 4 folhas, vaivém, pivotante)

    internal enum Giro { Normal, Vaivem, Pivotante }

    /// <summary>Ação executada para cada folha: nome, retângulo da folha, faces y0/y1 e lado da dobradiça.</summary>
    internal delegate void AcaoFolha(ReceitaBuilder b, string nome, RetXZ r, string y0, string y1, Dobradica dob);

    internal static ReceitaBuilder PortaGiro(string id, string nome, string grupo, string descricao, int folhas, Giro giro = Giro.Normal,
        ModeloFamilia modelo = ModeloFamilia.Porta, Action<ReceitaBuilder>? ajustes = null, AcaoFolha? porFolha = null)
    {
        var largura = folhas switch { 1 => 800, 2 => 1600, 3 => 2400, _ => 3200 };
        var b = Base(id, nome, grupo, descricao, modelo, largura);
        if (folhas == 2)
        {
            b.SimNao("Assimetrica", false, "Folhas de larguras diferentes (folha ativa + folha de passagem).", grupo: GrupoParametro.Construcao)
             .Comprimento("Folha_Ativa_Largura", 900, grupo: GrupoParametro.Construcao, descricao: "Largura da folha ativa quando assimétrica.");
        }
        if (giro == Giro.Pivotante)
        {
            b.Comprimento("Pivo_Distancia", 150, grupo: GrupoParametro.Construcao, descricao: "Distância do eixo do pivô à borda esquerda da folha (central = metade da folha).")
             .Padrao("Dobradicas", 0).Padrao("Largura", 1000);
        }
        if (giro == Giro.Vaivem) b.Padrao("Dobradicas", 0).Padrao("Fechadura", 0);
        if (folhas > 2) FolhasBasicas(b);
        ajustes?.Invoke(b);

        var q = Planos(b);
        Batente(b, q);

        // limites das folhas
        var limites = new List<(string A, string B)>();
        var d = b.Dist(q.XL0, q.XL1);
        if (folhas == 1) limites.Add((q.XL0, q.XL1));
        else if (folhas == 2)
        {
            var xm = b.X(q.XL0, $"if(Assimetrica, Folha_Ativa_Largura, ({d}) / 2)");
            limites.Add((q.XL0, b.X(xm, "-Folga / 2")));
            limites.Add((b.X(xm, "Folga / 2"), q.XL1));
        }
        else
        {
            for (var k = 0; k < folhas; k++)
            {
                var a = k == 0 ? q.XL0 : b.X(b.Fracao(Eixo.X, q.XL0, q.XL1, k, folhas), "Folga / 2");
                var c = k == folhas - 1 ? q.XL1 : b.X(b.Fracao(Eixo.X, q.XL0, q.XL1, k + 1, folhas), "-Folga / 2");
                limites.Add((a, c));
            }
        }

        for (var k = 0; k < limites.Count; k++)
        {
            var (a, c) = limites[k];
            var dob = k < folhas / 2.0 && !(folhas == 2 && k == 1) ? Dobradica.Esquerda : Dobradica.Direita;
            if (folhas == 1) dob = Dobradica.Esquerda;
            var r = new RetXZ(a, c, q.ZL0, q.ZL1);
            var nomeFolha = limites.Count == 1 ? "Folha" : $"Folha {k + 1}";
            // portas de giro: folha detalhada quando fechada, folha girada no ângulo "Abertura" quando aberta
            var visFechada = giro == Giro.Normal ? AberturaFolha.Fechada : null;
            if (giro == Giro.Normal) AberturaFolha.Garantir(b);
            Folha(b, nomeFolha, r, q.YF0, q.YF1, dob, ocultarPlanta: true, vis: visFechada, dobradicas: giro == Giro.Normal, extras: folhas <= 2);
            porFolha?.Invoke(b, nomeFolha, r, q.YF0, q.YF1, dob);

            var (xh, xt) = dob == Dobradica.Esquerda ? (a, c) : (c, a);
            switch (giro)
            {
                case Giro.Normal:
                    b.SimboloGiroPlanta($"Giro {nomeFolha}", xh, xt, q.YF0, true, visFechada);
                    b.SimboloAbertura($"Abertura {nomeFolha}", r, TipoFolha.Giro, dob, visFechada);
                    AberturaFolha.FolhaAberta(b, $"{nomeFolha} aberta", xh, xt, q.YF0, "Folha_Espessura", true, q.ZL0, q.ZL1, "Material_Folha", null);
                    break;
                case Giro.Vaivem:
                {
                    var ym = b.Meio(Eixo.Y, q.YF0, q.YF1);
                    b.SimboloGiroPlanta($"Giro {nomeFolha} lado A", xh, xt, ym, true, null);
                    b.SimboloGiroPlanta($"Giro {nomeFolha} lado B", xh, xt, ym, false, null);
                    b.SimboloAbertura($"Abertura {nomeFolha}", r, TipoFolha.Giro, dob, null);
                    var est = Est(SubcategoriaVetra.Ferragem, "Material_Ferragem", null, true, true);
                    var xp = b.X(xh, dob == Dobradica.Esquerda ? "Dobradica_Largura" : "-Dobradica_Largura");
                    b.Caixa($"{nomeFolha} pivô de piso", Eixo.Y, Ordem(b, xh, xp), (q.YF0, q.YF1), (Z0, q.ZL0), est);
                    break;
                }
                case Giro.Pivotante:
                {
                    var xp = b.X(a, "Pivo_Distancia");
                    var ym = b.Meio(Eixo.Y, q.YF0, q.YF1);
                    b.SimboloGiroPlanta("Giro pivô lado A", xp, c, ym, true, null);
                    b.SimboloGiroPlanta("Giro pivô lado B", xp, a, ym, false, null);
                    b.SimboloAbertura("Abertura pivotante", r, TipoFolha.PivoVertical, dob, null);
                    var est = Est(SubcategoriaVetra.Ferragem, "Material_Ferragem", null, true, true);
                    var px = (b.X(xp, "-Dobradica_Largura / 2"), b.X(xp, "Dobradica_Largura / 2"));
                    b.Caixa("Pivô inferior", Eixo.Y, px, (q.YF0, q.YF1), (Z0, q.ZL0), est);
                    b.Caixa("Pivô superior", Eixo.Y, px, (q.YF0, q.YF1), (q.ZL1, q.ZTi), est);
                    break;
                }
            }
        }

        b.TipoMedidas();
        if (folhas == 1)
        {
            b.TipoMedidas(("Largura", 600)).TipoMedidas(("Largura", 700)).TipoMedidas(("Largura", 900));
        }
        else
        {
            b.TipoMedidas(("Largura", largura + 200)).TipoMedidas(("Altura", 2400));
        }
        return b;
    }

    private static (string, string) Ordem(ReceitaBuilder b, string p, string q)
    {
        var a = b.AvaliarPadrao();
        return a.Posicao(p) <= a.Posicao(q) ? (p, q) : (q, p);
    }

    // ================================================================== portas de correr

    internal readonly record struct FolhaCorrer(TipoFolha Tipo, int Trilho);

    /// <summary>Folhas de correr dentro do vão (em trilhos), com transpasse entre folhas.</summary>
    internal static ReceitaBuilder PortaCorrerNoVao(string id, string nome, string grupo, string descricao, IReadOnlyList<FolhaCorrer> folhas,
        ModeloFamilia modelo = ModeloFamilia.Porta, Action<ReceitaBuilder>? ajustes = null, AcaoFolha? porFolha = null)
    {
        var n = folhas.Count;
        var trilhos = folhas.Max(f => f.Trilho) + 1;
        var b = Base(id, nome, grupo, descricao, modelo, n <= 2 ? 1600 : 2400);
        b.Comprimento("Transpasse", 50, grupo: GrupoParametro.Construcao, min: 0, descricao: "Sobreposição entre folhas vizinhas.")
         .Comprimento("Folga_Trilho", 10, grupo: GrupoParametro.Construcao)
         .SimNao("Trilho_Inferior", true)
         .Comprimento("Trilho_Altura", 10, grupo: GrupoParametro.Construcao)
         .Padrao("Folga_Piso", 15).Padrao("Dobradicas", 0).Padrao("Tipo_Folha", 4)
         .Padrao("Batente_Prof", Math.Max(140, 10 + trilhos * 50 + 20))
         .Formula("Folha_Recuo", "Folga_Trilho");
        if (n > 2) FolhasBasicas(b);
        ajustes?.Invoke(b);
        var q = Planos(b);
        Batente(b, q, batedor: false);
        b.CaixaXZ("Trilho inferior", new RetXZ(q.XEi, q.XDi, Z0, b.Z("Trilho_Altura")), q.YA, q.YB,
            Est(SubcategoriaVetra.Ferragem, "Material_Ferragem", "Trilho_Inferior"));

        var d = b.Dist(q.XL0, q.XL1);
        var lw = Canonica($"(({d}) + {n - 1} * Transpasse) / {n}");
        for (var i = 0; i < n; i++)
        {
            var x0 = i == 0 ? q.XL0 : b.X(q.XL0, Canonica($"{i} * ({lw} - Transpasse)"));
            var x1 = i == n - 1 ? q.XL1 : b.X(x0, lw);
            var y0 = b.Y(q.YA, Canonica($"Folga_Trilho + {folhas[i].Trilho} * (Folha_Espessura + Folga_Trilho)"));
            var y1 = b.Y(y0, "Folha_Espessura");
            var r = new RetXZ(x0, x1, q.ZL0, q.ZL1);
            var nomeFolha = n == 1 ? "Folha" : $"Folha {i + 1}";
            // a folha corre em direção ao lado mais próximo
            var dob = i < n / 2.0 ? Dobradica.Esquerda : Dobradica.Direita;
            Folha(b, nomeFolha, r, y0, y1, dob, ocultarPlanta: false, dobradicas: false, extras: n <= 2);
            porFolha?.Invoke(b, nomeFolha, r, y0, y1, dob);
            if (folhas[i].Tipo == TipoFolha.Correr)
                b.SimboloAbertura($"Sentido {nomeFolha}", r, TipoFolha.Correr, dob == Dobradica.Esquerda ? Dobradica.Direita : Dobradica.Esquerda, null);
        }
        b.TipoMedidas();
        b.TipoMedidas(("Largura", n <= 2 ? 2000 : 3000));
        b.TipoMedidas(("Altura", 2400));
        return b;
    }

    /// <summary>Folhas de correr aparentes, sobrepostas à face da parede, com trilho superior (ou operador automático).</summary>
    internal static ReceitaBuilder PortaCorrerSobrepor(string id, string nome, string grupo, string descricao, int folhas, bool automatica = false,
        Action<ReceitaBuilder>? ajustes = null, ModeloFamilia modelo = ModeloFamilia.Porta, bool celeiro = false)
    {
        var b = Base(id, nome, grupo, descricao, modelo, folhas == 1 ? 900 : 1600);
        if (celeiro)
        {
            b.SimNao("Rodizios", true, "Rodízios aparentes sobre o trilho.").Comprimento("Rodizio_Diametro", 80, grupo: GrupoParametro.Construcao)
             .Padrao("Tipo_Folha", 8).Padrao("Fechadura", 0).PadraoTexto("Material_Ferragem", "Aço preto");
        }
        b.Comprimento("Sobreposicao", 50, grupo: GrupoParametro.Construcao, descricao: "Quanto a folha ultrapassa o vão de cada lado.")
         .Comprimento("Folga_Parede", 15, grupo: GrupoParametro.Construcao)
         .Comprimento("Trilho_Altura", automatica ? 150 : 80, grupo: GrupoParametro.Construcao, descricao: automatica ? "Altura da caixa do operador." : null)
         .Comprimento("Trilho_Profundidade", automatica ? 180 : 60, grupo: GrupoParametro.Construcao)
         .Padrao("Batente_Face", 20).Padrao("Dobradicas", 0).Padrao("Folga_Piso", 10);
        if (automatica)
        {
            b.SimNao("Sensor", true, "Sensor de presença sobre o operador.")
             .Comprimento("Sensor_Largura", 200, grupo: GrupoParametro.Construcao)
             .Comprimento("Sensor_Altura", 40, grupo: GrupoParametro.Construcao)
             .Padrao("Tipo_Folha", 4).Padrao("Fechadura", 0).PadraoTexto("Material_Folha", "Alumínio anodizado");
        }
        ajustes?.Invoke(b);
        var q = Planos(b);
        // revestimento do vão (batente fino) sem bandeira
        Batente(b, q, comBandeira: false, batedor: false);

        var yf1 = b.Y(q.YA, "-Folga_Parede");
        var yf0 = b.Y(yf1, "-Folha_Espessura");
        var zf0 = b.Z("Folga_Piso");
        var zf1 = b.Z(q.ZT, "Sobreposicao");
        var xa = b.X(q.XE, "-Sobreposicao");
        var xb = b.X(q.XD, "Sobreposicao");
        if (folhas == 1)
        {
            var r = new RetXZ(xa, xb, zf0, zf1);
            Folha(b, "Folha", r, yf0, yf1, Dobradica.Esquerda, false, dobradicas: false);
            b.SimboloAbertura("Sentido da folha", r, TipoFolha.Correr, Dobradica.Direita, null);
            var xTrilho = b.X(q.XD, "Largura + 2 * Sobreposicao");
            Trilho(b, xa, xTrilho, zf1, yf0, q.YA, automatica);
        }
        else
        {
            var r1 = new RetXZ(xa, b.X("-Folga / 2"), zf0, zf1);
            var r2 = new RetXZ(b.X("Folga / 2"), xb, zf0, zf1);
            Folha(b, "Folha 1", r1, yf0, yf1, Dobradica.Esquerda, false, dobradicas: false);
            Folha(b, "Folha 2", r2, yf0, yf1, Dobradica.Direita, false, dobradicas: false);
            b.SimboloAbertura("Sentido da folha 1", r1, TipoFolha.Correr, Dobradica.Esquerda, null);
            b.SimboloAbertura("Sentido da folha 2", r2, TipoFolha.Correr, Dobradica.Direita, null);
            Trilho(b, b.X(q.XE, "-(Largura / 2 + 2 * Sobreposicao)"), b.X(q.XD, "Largura / 2 + 2 * Sobreposicao"), zf1, yf0, q.YA, automatica);
        }
        if (celeiro)
        {
            var retas = folhas == 1 ? new[] { (xa, xb) } : new[] { (xa, b.X("-Folga / 2")), (b.X("Folga / 2"), xb) };
            var k = 0;
            foreach (var (a, c) in retas)
            foreach (var f in new[] { 1, 3 })
            {
                var xc = b.Fracao(Eixo.X, a, c, f, 4);
                b.Caixa($"Rodízio {++k}", Eixo.Y, (b.X(xc, "-Rodizio_Diametro / 2"), b.X(xc, "Rodizio_Diametro / 2")), (yf0, yf1),
                    (b.Z(zf1, "-Rodizio_Diametro / 2"), b.Z(zf1, "Rodizio_Diametro / 2")), Est(SubcategoriaVetra.Ferragem, "Material_Ferragem", "Rodizios", fino: true));
            }
        }
        b.TipoMedidas();
        b.TipoMedidas(("Largura", folhas == 1 ? 1000 : 2000));
        return b;
    }

    private static void Trilho(ReceitaBuilder b, string x0, string x1, string z, string yFolha, string yParede, bool automatica)
    {
        var y0 = b.Y(yParede, "-Trilho_Profundidade");
        b.Caixa(automatica ? "Operador automático" : "Trilho superior", Eixo.X, (x0, x1), (y0, yParede), (z, b.Z(z, "Trilho_Altura")),
            Est(SubcategoriaVetra.Ferragem, "Material_Ferragem"));
        if (!automatica) return;
        var xs0 = b.X("-Sensor_Largura / 2");
        b.Caixa("Sensor de presença", Eixo.X, (xs0, b.X(xs0, "Sensor_Largura")), (b.Y(y0, "-Sensor_Altura"), y0), (z, b.Z(z, "Sensor_Altura")),
            Est(SubcategoriaVetra.Acessorio, "Material_Ferragem", "Sensor", fino: true));
        _ = yFolha;
    }

    /// <summary>Folhas que correm para dentro da parede (kit embutido), com batente fendido e vazio do bolsão.</summary>
    internal static ReceitaBuilder PortaCorrerEmbutida(string id, string nome, string grupo, string descricao, int folhas)
    {
        var b = Base(id, nome, grupo, descricao, ModeloFamilia.Porta, folhas == 1 ? 800 : 1600);
        b.Comprimento("Transpasse", 40, grupo: GrupoParametro.Construcao, descricao: "Quanto a folha fechada permanece dentro do bolsão.")
         .Comprimento("Folga_Trilho", 10, grupo: GrupoParametro.Construcao)
         .Padrao("Batente_Prof", 150).Padrao("Dobradicas", 0).Padrao("Fechadura", 0);
        var q = Planos(b);
        var yi0 = b.Y("-(Folha_Espessura / 2 + Folga_Trilho)");
        var yi1 = b.Y("Folha_Espessura / 2 + Folga_Trilho");
        var yf0 = b.Y("-Folha_Espessura / 2");
        var yf1 = b.Y("Folha_Espessura / 2");
        var est = Est(SubcategoriaVetra.Moldura, "Material_Batente");
        b.CaixaXZ("Travessa superior", new RetXZ(q.XE, q.XD, q.ZTi, q.ZT), q.YA, q.YB, est);
        // batentes fendidos (a folha passa entre as duas metades)
        void BatenteFendido(string lado, string xa, string xb)
        {
            b.CaixaXZ($"Batente {lado} frente", new RetXZ(xa, xb, Z0, q.ZTi), q.YA, yi0, est);
            b.CaixaXZ($"Batente {lado} trás", new RetXZ(xa, xb, Z0, q.ZTi), yi1, q.YB, est);
        }
        BatenteFendido("direito", q.XDi, q.XD);
        if (folhas == 2) BatenteFendido("esquerdo", q.XE, q.XEi);
        else b.CaixaXZ("Batente esquerdo", new RetXZ(q.XE, q.XEi, Z0, q.ZTi), q.YA, q.YB, est);
        Guarnicoes(b, q.XEi, q.XDi, q.ZTi, q.YA, q.YB);

        var zf0 = q.ZL0;
        var zf1 = b.Z(q.ZTi, "-Folga");
        if (folhas == 1)
        {
            var r = new RetXZ(q.XL0, b.X(q.XD, "Transpasse"), zf0, zf1);
            Folha(b, "Folha", r, yf0, yf1, Dobradica.Esquerda, false, dobradicas: false);
            b.SimboloAbertura("Sentido da folha", r, TipoFolha.Correr, Dobradica.Direita, null);
            b.Caixa("Bolsão na parede", Eixo.Y, (q.XD, b.X(q.XD, "Largura + Transpasse")), (yi0, yi1), (Z0, q.ZT), EstiloForma.Corte);
        }
        else
        {
            var r1 = new RetXZ(b.X(q.XE, "-Transpasse"), b.X("-Folga / 2"), zf0, zf1);
            var r2 = new RetXZ(b.X("Folga / 2"), b.X(q.XD, "Transpasse"), zf0, zf1);
            Folha(b, "Folha 1", r1, yf0, yf1, Dobradica.Esquerda, false, dobradicas: false);
            Folha(b, "Folha 2", r2, yf0, yf1, Dobradica.Direita, false, dobradicas: false);
            b.SimboloAbertura("Sentido da folha 1", r1, TipoFolha.Correr, Dobradica.Esquerda, null);
            b.SimboloAbertura("Sentido da folha 2", r2, TipoFolha.Correr, Dobradica.Direita, null);
            b.Caixa("Bolsão esquerdo", Eixo.Y, (b.X(q.XE, "-(Largura / 2 + Transpasse)"), q.XE), (yi0, yi1), (Z0, q.ZT), EstiloForma.Corte);
            b.Caixa("Bolsão direito", Eixo.Y, (q.XD, b.X(q.XD, "Largura / 2 + Transpasse")), (yi0, yi1), (Z0, q.ZT), EstiloForma.Corte);
        }
        b.TipoMedidas();
        b.TipoMedidas(("Largura", folhas == 1 ? 900 : 1800));
        return b;
    }

    // ================================================================== sanfonada

    internal static ReceitaBuilder Sanfonada()
    {
        var b = Base("POR-SAN", "Vetra Porta Sanfonada", "Porta sanfonada (dobrável / bifold)",
            "Porta dobrável com 2 a 8 painéis; o número de painéis é paramétrico.", ModeloFamilia.Porta, 1200);
        b.Inteiro("Paineis", 4, 2, 8, "Número de painéis.", coluna: true)
         .Comprimento("Sanfona_Profundidade", 150, grupo: GrupoParametro.Construcao, descricao: "Profundidade do zigue-zague no símbolo em planta.")
         .Padrao("Dobradicas", 0).Padrao("Folha_Espessura", 25);
        b.Cobre("1.4 Porta sanfonada (dobrável / bifold)", "2, 4, 6 ou mais painéis", "Abertura para um lado ou para os dois lados");
        var q = Planos(b);
        Batente(b, q, batedor: false);
        var d = b.Dist(q.XL0, q.XL1);
        var yz = b.Y(q.YF0, "-Sanfona_Profundidade");
        for (var i = 1; i <= 8; i++)
        {
            var x0 = i == 1 ? q.XL0 : b.X(q.XL0, Canonica($"({d}) * {i - 1} / Paineis"));
            var x1 = b.X(q.XL0, Canonica($"({d}) * {i} / Paineis"));
            var vis = $"Paineis > {i - 1}";
            b.CaixaXZ($"Painel {i}", new RetXZ(x0, x1, q.ZL0, q.ZL1), q.YF0, q.YF1, Est(SubcategoriaVetra.Folha, "Material_Folha", vis, true));
            var (ya, yb) = i % 2 == 1 ? (q.YF0, yz) : (yz, q.YF0);
            b.Simbolo($"Dobra {i}", VistaSimbolo.Planta, Contorno.Em(x0, ya).Linha(x1, yb), vis);
        }
        b.TipoMedidas().TipoMedidas(("Largura", 1600), ("Paineis", 6)).TipoMedidas(("Largura", 800), ("Paineis", 2));
        return b;
    }

    // ================================================================== porta de vidro temperado (sem caixilho)

    internal static ReceitaBuilder VidroTemperado(string id, string nome, string descricao, int folhas, bool pivoPiso)
    {
        var b = Base(id, nome, "Porta de vidro", descricao, ModeloFamilia.Porta, folhas == 1 ? 900 : 1600);
        b.Comprimento("Ferragem_Comprimento", 150, grupo: GrupoParametro.Construcao, descricao: "Comprimento das ferragens de fixação (patch fittings).")
         .Comprimento("Ferragem_Altura", 60, grupo: GrupoParametro.Construcao)
         .Comprimento("Puxador_Base", 800, grupo: GrupoParametro.Construcao)
         .Comprimento("Puxador_Altura", 600, grupo: GrupoParametro.Construcao)
         .Padrao("Folha_Espessura", 10).Padrao("Guarnicao", 0).Padrao("Folga", 4)
         .PadraoTexto("Material_Folha", "Vidro").PadraoTexto("Material_Ferragem", "Aço inox");
        if (pivoPiso) b.Comprimento("Pivo_Distancia", 100, grupo: GrupoParametro.Construcao);
        var xe = b.X("-Largura / 2");
        var xd = b.X("Largura / 2");
        var y0 = b.Y("-Folha_Espessura / 2");
        var y1 = b.Y("Folha_Espessura / 2");
        var z0 = b.Z("Folga_Piso");
        var z1 = b.Z("Altura - Folga");
        var limites = folhas == 1
            ? new[] { (b.X(xe, "Folga"), b.X(xd, "-Folga")) }
            : new[] { (b.X(xe, "Folga"), b.X("-Folga / 2")), (b.X("Folga / 2"), b.X(xd, "-Folga")) };
        var fer = Est(SubcategoriaVetra.Ferragem, "Material_Ferragem", null, true, true);
        for (var k = 0; k < limites.Length; k++)
        {
            var (a, c) = limites[k];
            var dob = k == 0 ? Dobradica.Esquerda : Dobradica.Direita;
            var nomeF = folhas == 1 ? "Folha" : $"Folha {k + 1}";
            var r = new RetXZ(a, c, z0, z1);
            b.CaixaXZ(nomeF, r, y0, y1, Est(SubcategoriaVetra.Vidro, "Material_Vidro", null, true));
            var xh = dob == Dobradica.Esquerda ? a : c;
            var xl = dob == Dobradica.Esquerda ? c : a;
            var s = dob == Dobradica.Esquerda ? "" : "-";
            var xf = b.X(xh, s + "Ferragem_Comprimento");
            var yf = (b.Y(y0, "-Dobradica_Projecao"), b.Y(y1, "Dobradica_Projecao"));
            b.Caixa($"{nomeF} ferragem inferior", Eixo.Y, Ordem(b, xh, xf), yf, (z0, b.Z(z0, "Ferragem_Altura")), fer);
            b.Caixa($"{nomeF} ferragem superior", Eixo.Y, Ordem(b, xh, xf), yf, (b.Z(z1, "-Ferragem_Altura"), z1), fer);
            var sp = dob == Dobradica.Esquerda ? "-" : "";
            var xp0 = b.X(xl, sp + "Puxador_Recuo");
            var xp = Ordem(b, xp0, b.X(xp0, sp + "Puxador_Secao"));
            var zp = (b.Z("Puxador_Base"), b.Z(b.Z("Puxador_Base"), "Puxador_Altura"));
            b.Caixa($"{nomeF} puxador interno", Eixo.Y, xp, (b.Y(y0, "-Puxador_Projecao"), y0), zp, Est(SubcategoriaVetra.Ferragem, "Material_Ferragem", "Fechadura", true, true));
            b.Caixa($"{nomeF} puxador externo", Eixo.Y, xp, (y1, b.Y(y1, "Puxador_Projecao")), zp, Est(SubcategoriaVetra.Ferragem, "Material_Ferragem", "Fechadura", true, true));
            if (pivoPiso)
            {
                var xpv = b.X(xh, s + "Pivo_Distancia");
                b.SimboloGiroPlanta($"Giro {nomeF} lado A", xpv, xl, b.Y("-Folha_Espessura / 2"), true, null);
                b.SimboloGiroPlanta($"Giro {nomeF} lado B", xpv, xh, b.Y("-Folha_Espessura / 2"), false, null);
                b.Caixa($"{nomeF} pivô de piso", Eixo.Y, Ordem(b, b.X(xpv, "-Dobradica_Largura"), b.X(xpv, "Dobradica_Largura")), yf, (Z0, z0), fer);
            }
            else
            {
                b.SimboloGiroPlanta($"Giro {nomeF}", xh, xl, y0, true, null);
            }
            b.SimboloAbertura($"Abertura {nomeF}", r, pivoPiso ? TipoFolha.PivoVertical : TipoFolha.Giro, dob, null);
        }
        b.TipoMedidas();
        b.TipoMedidas(("Largura", folhas == 1 ? 1000 : 1800), ("Altura", 2200));
        return b;
    }

    // ================================================================== garagem e portões

    internal enum Garagem { Enrolar, Seccional, Basculante }

    internal static ReceitaBuilder PortaGaragem(string id, string nome, string grupo, string descricao, Garagem tipo, bool portao = false)
    {
        var b = Base(id, nome, grupo, descricao, ModeloFamilia.Porta, 3000, 2400);
        b.Comprimento("Parede_Espessura", 200, grupo: GrupoParametro.Construcao, descricao: "Espessura da parede (posiciona elementos na face).")
         .Comprimento("Guia_Largura", 60, grupo: GrupoParametro.Construcao)
         .Comprimento("Guia_Profundidade", 80, grupo: GrupoParametro.Construcao)
         .Comprimento("Painel_Espessura", 40, grupo: GrupoParametro.Construcao)
         .Comprimento("Folga_Parede", 20, grupo: GrupoParametro.Construcao)
         .SimNao("Fechada", true, "Exibe a cortina/painel na posição fechada.")
         .Padrao("Guarnicao", 0).Padrao("Fechadura", 0).Padrao("Dobradicas", 0)
         .PadraoTexto("Material_Folha", "Aço galvanizado").PadraoTexto("Material_Batente", "Aço galvanizado").Texto("Acionamento", "Manual");
        var xe = b.X("-Largura / 2");
        var xd = b.X("Largura / 2");
        var zt = b.Z("Altura");
        var yw = b.Y("-Parede_Espessura / 2");
        var est = Est(SubcategoriaVetra.Moldura, "Material_Batente");
        var folha = Est(SubcategoriaVetra.Folha, "Material_Folha", "Fechada");
        switch (tipo)
        {
            case Garagem.Enrolar:
            {
                b.Comprimento("Caixa_Altura", 400, grupo: GrupoParametro.Construcao, descricao: "Altura da caixa do rolo.")
                 .Comprimento("Caixa_Profundidade", 450, grupo: GrupoParametro.Construcao)
                 .Inteiro("Laminas_Cortina", 20, 1, 40, "Quantidade de frisos (lâminas) visíveis.")
                 .Comprimento("Friso_Altura", 10, grupo: GrupoParametro.Construcao);
                b.Cobre("Enrolar (lâminas de aço)");
                var yg0 = b.Y("-Guia_Profundidade / 2");
                var yg1 = b.Y("Guia_Profundidade / 2");
                b.Caixa("Guia esquerda", Eixo.Y, (xe, b.X(xe, "Guia_Largura")), (yg0, yg1), (Z0, zt), est);
                b.Caixa("Guia direita", Eixo.Y, (b.X(xd, "-Guia_Largura"), xd), (yg0, yg1), (Z0, zt), est);
                b.Caixa("Caixa do rolo", Eixo.X, (b.X(xe, "-Guia_Largura"), b.X(xd, "Guia_Largura")), (b.Y(yw, "-Caixa_Profundidade"), yw), (zt, b.Z(zt, "Caixa_Altura")), est);
                var rc = new RetXZ(b.X(xe, "Guia_Largura / 2"), b.X(xd, "-Guia_Largura / 2"), Z0, zt);
                var yc0 = b.Y("-Painel_Espessura / 2");
                var yc1 = b.Y("Painel_Espessura / 2");
                b.Inteiro("Tipo_Cortina", 1, 1, 3, "1 lâminas fechadas, 2 transvision (vazada), 3 microperfurada.", coluna: true)
                 .Comprimento("Regua_Transvision", 60, grupo: GrupoParametro.Construcao, descricao: "Altura das réguas da cortina transvision.");
                b.CaixaXZ("Cortina", rc, yc0, yc1, Est(SubcategoriaVetra.Folha, "Material_Folha", "and(Fechada, not(Tipo_Cortina = 2))"));
                b.Laminas("Friso", rc, b.Y(yc0, "-Friso_Altura / 2"), yc0, "Laminas_Cortina", 40, "Friso_Altura", "Material_Folha", "and(Fechada, Tipo_Cortina = 1)",
                    SubcategoriaVetra.Folha);
                b.Laminas("Régua transvision", rc, yc0, yc1, "Laminas_Cortina", 40, "Regua_Transvision", "Material_Folha", "and(Fechada, Tipo_Cortina = 2)",
                    SubcategoriaVetra.Folha);
                break;
            }
            case Garagem.Seccional:
            {
                b.Inteiro("Secoes", 5, 2, 8, "Número de seções horizontais.", coluna: true)
                 .SimNao("Trilhos_Teto", true, "Trilhos horizontais sob o teto.")
                 .Comprimento("Sobreposicao", 50, grupo: GrupoParametro.Construcao);
                b.Cobre("Seccional (painéis articulados)");
                var yp1 = b.Y(yw, "-Folga_Parede");
                var yp0 = b.Y(yp1, "-Painel_Espessura");
                var xa = b.X(xe, "-Sobreposicao");
                var xb = b.X(xd, "Sobreposicao");
                for (var k = 1; k <= 8; k++)
                {
                    var z0 = k == 1 ? Z0 : b.Z(Canonica($"Altura * {k - 1} / Secoes"));
                    var z1 = b.Z(Canonica($"Altura * {k} / Secoes"));
                    b.Caixa($"Seção {k}", Eixo.Y, (xa, xb), (yp0, yp1), (z0, z1), Est(SubcategoriaVetra.Folha, "Material_Folha", $"and(Fechada, Secoes > {k - 1})"));
                }
                var ytr = b.Y(yp0, "-Altura");
                var ztr = b.Z(zt, "Guia_Largura");
                b.Caixa("Guia vertical esquerda", Eixo.Y, (b.X(xa, "-Guia_Largura"), xa), (b.Y(yp0, "-Guia_Profundidade"), yp1), (Z0, zt), est);
                b.Caixa("Guia vertical direita", Eixo.Y, (xb, b.X(xb, "Guia_Largura")), (b.Y(yp0, "-Guia_Profundidade"), yp1), (Z0, zt), est);
                b.Caixa("Trilho de teto esquerdo", Eixo.Y, (b.X(xa, "-Guia_Largura"), xa), (ytr, yp0), (zt, ztr), Est(SubcategoriaVetra.Moldura, "Material_Batente", "Trilhos_Teto"));
                b.Caixa("Trilho de teto direito", Eixo.Y, (xb, b.X(xb, "Guia_Largura")), (ytr, yp0), (zt, ztr), Est(SubcategoriaVetra.Moldura, "Material_Batente", "Trilhos_Teto"));
                break;
            }
            case Garagem.Basculante:
            {
                b.Comprimento("Sobreposicao", 50, grupo: GrupoParametro.Construcao)
                 .Comprimento("Contrapeso_Largura", 120, grupo: GrupoParametro.Construcao);
                b.Cobre(portao ? "Portão basculante" : "Basculante (abre para cima)");
                var yp1 = b.Y(yw, "-Folga_Parede");
                var yp0 = b.Y(yp1, "-Painel_Espessura");
                var xa = b.X(xe, "-Sobreposicao");
                var xb = b.X(xd, "Sobreposicao");
                var zb = b.Z(zt, "Sobreposicao");
                b.Caixa("Quadro esquerdo", Eixo.Y, (b.X(xa, "-Guia_Largura"), xa), (b.Y(yp0, "-Guia_Profundidade"), yp1), (Z0, zb), est);
                b.Caixa("Quadro direito", Eixo.Y, (xb, b.X(xb, "Guia_Largura")), (b.Y(yp0, "-Guia_Profundidade"), yp1), (Z0, zb), est);
                b.Caixa("Contrapeso esquerdo", Eixo.Y, (b.X(xa, "-Contrapeso_Largura"), b.X(xa, "-Guia_Largura")), (b.Y(yp0, "-Guia_Profundidade"), yp0),
                    (b.Fracao(Eixo.Z, Z0, zb, 1, 3), b.Fracao(Eixo.Z, Z0, zb, 2, 3)), est);
                b.Caixa("Contrapeso direito", Eixo.Y, (b.X(xb, "Guia_Largura"), b.X(xb, "Contrapeso_Largura")), (b.Y(yp0, "-Guia_Profundidade"), yp0),
                    (b.Fracao(Eixo.Z, Z0, zb, 1, 3), b.Fracao(Eixo.Z, Z0, zb, 2, 3)), est);
                var rp = new RetXZ(xa, xb, b.Z("Folga_Piso"), zb);
                if (portao)
                {
                    ParametrosPreenchimento(b);
                    b.Comprimento("Quadro_Perfil", 60, grupo: GrupoParametro.Construcao);
                    var ri = b.AnelXZ("Quadro do portão", rp, "Quadro_Perfil", yp0, yp1, folha);
                    Preenchimento(b, "Folha", ri, yp0, yp1, "Fechada");
                }
                else
                {
                    b.CaixaXZ("Painel basculante", rp, yp0, yp1, folha);
                }
                b.SimboloAbertura("Abertura basculante", rp, TipoFolha.MaximAr, Dobradica.Esquerda, null);
                break;
            }
        }
        b.TipoMedidas().TipoMedidas(("Largura", 2500), ("Altura", 2200)).TipoMedidas(("Largura", 5000));
        return b;
    }

    internal enum TipoPortao { Correr, Giro1, Giro2, Correr2, CorrerSuspenso, Telescopico, PivoCentral }

    /// <summary>Desenho próprio do preenchimento de um quadro de portão (nome, retângulo interno, faces y0/y1, ocultar em planta).</summary>
    internal delegate void DesenhoPortao(ReceitaBuilder b, string nome, RetXZ ri, string y0, string y1, bool ocultarPlanta);

    /// <summary>Parâmetros de preenchimento de portões (barras, chapa, lambril, gradil, ripado).</summary>
    internal static void ParametrosPreenchimento(ReceitaBuilder b)
    {
        b.Inteiro("Tipo_Preenchimento", 1, 1, 5, "1 barras verticais, 2 chapa cega, 3 lambril horizontal, 4 gradil (barras + travessas), 5 ripado vertical.", coluna: true)
         .Inteiro("Barras", 20, 2, 40, "Quantidade de barras verticais (preenchimentos 1 e 4).", coluna: true)
         .Comprimento("Barra_Largura", 25, grupo: GrupoParametro.Construcao)
         .Inteiro("Travessas", 2, 1, 6, "Travessas horizontais do gradil (preenchimento 4).")
         .Inteiro("Ripas", 12, 2, 16, "Quantidade de ripas verticais (preenchimento 5).")
         .Comprimento("Ripa_Largura", 90, grupo: GrupoParametro.Construcao)
         .Comprimento("Chapa_Espessura", 3, grupo: GrupoParametro.Construcao)
         .Padrao("Friso_Largura", 10).Padrao("Reguas_Folha", 10);
    }

    /// <summary>Preenchimento de um quadro de portão conforme <c>Tipo_Preenchimento</c>.</summary>
    internal static void Preenchimento(ReceitaBuilder b, string nome, RetXZ ri, string y0, string y1, string? vis, bool ocultarPlanta = false,
        string mat = "Material_Folha")
    {
        string? V(string c) => E(vis, c);
        b.Barras(nome + " barra", ri, y0, y1, "Barras", 40, "Barra_Largura", mat, V("or(Tipo_Preenchimento = 1, Tipo_Preenchimento = 4)"), ocultarPlanta);
        b.Laminas(nome + " travessa", ri, y0, y1, "Travessas", 6, "Barra_Largura", mat, V("Tipo_Preenchimento = 4"), SubcategoriaVetra.Acessorio, ocultarPlanta);
        var dz = b.Dist(ri.Z0, ri.Z1);
        b.Laminas(nome + " régua", ri, y0, y1, "Reguas_Folha", 12, Canonica($"({dz}) / (Reguas_Folha + 1) - Friso_Largura"), mat, V("Tipo_Preenchimento = 3"),
            SubcategoriaVetra.Folha, ocultarPlanta);
        b.Barras(nome + " ripa", ri, y0, y1, "Ripas", 16, "Ripa_Largura", mat, V("Tipo_Preenchimento = 5"), ocultarPlanta);
        var yc0 = b.Y(y0, Canonica($"(({b.Dist(y0, y1)}) - Chapa_Espessura) / 2"));
        b.CaixaXZ(nome + " chapa", ri, yc0, b.Y(yc0, "Chapa_Espessura"), Est(SubcategoriaVetra.Folha, mat, V("Tipo_Preenchimento = 2"), ocultarPlanta));
    }

    /// <summary>Parâmetros de portão de muro: pilares com chapéu, cobertura de entrada, caixa de correspondência e interfone.</summary>
    internal static void ParametrosMuro(ReceitaBuilder b, bool ligado)
    {
        b.SimNao("Pilares", ligado, "Pilares laterais de alvenaria (portão de muro).")
         .Comprimento("Pilar_Largura", 300, grupo: GrupoParametro.Construcao)
         .Comprimento("Pilar_Projecao", 100, grupo: GrupoParametro.Construcao, descricao: "Quanto o pilar avança além da face externa do muro.")
         .Comprimento("Pilar_Altura_Extra", 300, grupo: GrupoParametro.Construcao, descricao: "Altura do pilar acima do portão.")
         .SimNao("Chapeu", ligado, "Chapéu (capa) no topo dos pilares.")
         .Comprimento("Chapeu_Aba", 40, grupo: GrupoParametro.Construcao)
         .Comprimento("Chapeu_Altura", 60, grupo: GrupoParametro.Construcao)
         .SimNao("Cobertura_Entrada", false, "Cobertura (marquise) sobre o portão.")
         .Comprimento("Cobertura_Projecao", 800, grupo: GrupoParametro.Construcao)
         .Comprimento("Cobertura_Espessura", 80, grupo: GrupoParametro.Construcao)
         .SimNao("Caixa_Correio", ligado, "Caixa de correspondência no pilar direito.")
         .SimNao("Interfone", ligado, "Interfone / videoporteiro no pilar esquerdo.")
         .Material("Material_Pilar", "Alvenaria revestida")
         .Material("Material_Cobertura", "Concreto");
    }

    /// <summary>Pilares, chapéu, cobertura e acessórios de muro entre <paramref name="xe"/> e <paramref name="xd"/>.</summary>
    internal static void Muro(ReceitaBuilder b, string xe, string xd, string zTopo)
    {
        var yi = b.Y("-Parede_Espessura / 2");
        var yx = b.Y("Parede_Espessura / 2 + Pilar_Projecao");
        var zp = b.Z(zTopo, "Pilar_Altura_Extra");
        var zc = b.Z(zp, "Chapeu_Altura");
        var est = Est(SubcategoriaVetra.Estrutura, "Material_Pilar", "Pilares");
        var estC = Est(SubcategoriaVetra.Estrutura, "Material_Pilar", "and(Pilares, Chapeu)");
        var pe0 = b.X(xe, "-Pilar_Largura");
        var pd1 = b.X(xd, "Pilar_Largura");
        foreach (var (lado, a, c) in new[] { ("esquerdo", pe0, xe), ("direito", xd, pd1) })
        {
            b.Caixa($"Pilar {lado}", Eixo.Z, (a, c), (yi, yx), (Z0, zp), est);
            b.Caixa($"Chapéu {lado}", Eixo.Z, (b.X(a, "-Chapeu_Aba"), b.X(c, "Chapeu_Aba")), (b.Y(yi, "-Chapeu_Aba"), b.Y(yx, "Chapeu_Aba")), (zp, zc), estC);
        }
        b.Caixa("Cobertura de entrada", Eixo.X, (pe0, pd1), (yi, b.Y(yx, "Cobertura_Projecao")), (zp, b.Z(zp, "Cobertura_Espessura")),
            Est(SubcategoriaVetra.Estrutura, "Material_Cobertura", "Cobertura_Entrada"));
        var fer = Est(SubcategoriaVetra.Acessorio, "Material_Ferragem", "and(Pilares, Caixa_Correio)", fino: true);
        var xcc = b.Meio(Eixo.X, xd, pd1);
        b.Caixa("Caixa de correspondência", Eixo.Y, (b.X(xcc, "-Pilar_Largura / 3"), b.X(xcc, "Pilar_Largura / 3")), (yx, b.Y(yx, "Puxador_Projecao")),
            (b.Z("Macaneta_Altura"), b.Z(b.Z("Macaneta_Altura"), "Pilar_Largura")), fer);
        var xci = b.Meio(Eixo.X, pe0, xe);
        b.Caixa("Interfone", Eixo.Y, (b.X(xci, "-Pilar_Largura / 4"), b.X(xci, "Pilar_Largura / 4")), (yx, b.Y(yx, "Puxador_Secao")),
            (b.Z("Macaneta_Altura + Pilar_Largura"), b.Z("Macaneta_Altura + 2 * Pilar_Largura")),
            Est(SubcategoriaVetra.Acessorio, "Material_Ferragem", "and(Pilares, Interfone)", fino: true));
    }

    /// <summary>Postigo (portinhola de pedestre) desenhado dentro de uma folha de portão.</summary>
    internal static void ParametrosPostigo(ReceitaBuilder b) =>
        b.SimNao("Postigo", false, "Postigo (porta de pedestre) dentro da folha do portão.")
         .Comprimento("Postigo_Largura", 900, grupo: GrupoParametro.Construcao)
         .Comprimento("Postigo_Altura", 2000, grupo: GrupoParametro.Construcao, descricao: "Altura do postigo a partir do piso.")
         .Comprimento("Postigo_Afastamento", 150, grupo: GrupoParametro.Construcao, descricao: "Distância do postigo à borda da folha.");

    internal static void Postigo(ReceitaBuilder b, RetXZ ri, string y0, string y1)
    {
        var x0 = b.X(ri.X0, "Postigo_Afastamento");
        var rp = new RetXZ(x0, b.X(x0, "Postigo_Largura"), ri.Z0, b.Z("Postigo_Altura"));
        b.AnelXZ("Postigo", rp, "Quadro_Perfil", y0, y1, Est(SubcategoriaVetra.Folha, "Material_Folha", "Postigo"));
        b.SimboloAbertura("Abertura do postigo", rp, TipoFolha.Giro, Dobradica.Esquerda, "Postigo");
    }

    /// <summary>Parâmetros comuns de portões (quadro, preenchimento, muro).</summary>
    internal static void ParametrosPortao(ReceitaBuilder b, bool muro, bool preenchimento = true)
    {
        if (preenchimento) ParametrosPreenchimento(b);
        b.Comprimento("Quadro_Perfil", 60, grupo: GrupoParametro.Construcao)
         .Comprimento("Quadro_Profundidade", 50, grupo: GrupoParametro.Construcao)
         .Comprimento("Parede_Espessura", 200, grupo: GrupoParametro.Construcao)
         .Padrao("Guarnicao", 0).Padrao("Folga_Piso", 50).Padrao("Dobradicas", 1)
         .PadraoTexto("Material_Folha", "Aço pintado").PadraoTexto("Material_Batente", "Aço pintado").PadraoTexto("Material_Ferragem", "Aço pintado")
         .PadraoTexto("Uso", "Externa").Texto("Acionamento", "Manual");
        ParametrosMuro(b, muro);
    }

    internal static ReceitaBuilder Portao(string id, string nome, string descricao, TipoPortao tipo, bool muro = false, Action<ReceitaBuilder>? ajustes = null,
        DesenhoPortao? desenho = null)
    {
        var b = Base(id, nome, "Portões", descricao, ModeloFamilia.Porta, tipo is TipoPortao.Giro1 or TipoPortao.PivoCentral ? 1200 : 3000, 2100);
        ParametrosPortao(b, muro, desenho == null);
        var postigo = desenho == null && tipo is not (TipoPortao.Giro1 or TipoPortao.PivoCentral);
        if (postigo) ParametrosPostigo(b);
        ajustes?.Invoke(b);
        void Preencher(string n, RetXZ ri, string y0, string y1, bool oculta)
        {
            if (desenho != null) desenho(b, n, ri, y0, y1, oculta);
            else Preenchimento(b, n, ri, y0, y1, null, oculta);
        }
        void Postigo_(RetXZ ri, string y0, string y1)
        {
            if (postigo) Postigo(b, ri, y0, y1);
        }
        var xe = b.X("-Largura / 2");
        var xd = b.X("Largura / 2");
        var z0 = b.Z("Folga_Piso");
        var z1 = b.Z("Altura");
        var folha = Est(SubcategoriaVetra.Folha, "Material_Folha");
        switch (tipo)
        {
            case TipoPortao.Correr:
            case TipoPortao.Correr2:
            {
                b.Comprimento("Sobreposicao", 100, grupo: GrupoParametro.Construcao).Comprimento("Trilho_Altura", 30, grupo: GrupoParametro.Construcao);
                b.Cobre("Portão de correr");
                var yw = b.Y("-Parede_Espessura / 2");
                var yq1 = b.Y(yw, "-Folga");
                var yq0 = b.Y(yq1, "-Quadro_Profundidade");
                var fer = Est(SubcategoriaVetra.Ferragem, "Material_Ferragem");
                if (tipo == TipoPortao.Correr)
                {
                    var r = new RetXZ(b.X(xe, "-Sobreposicao"), b.X(xd, "Sobreposicao"), z0, z1);
                    var ri = b.AnelXZ("Quadro do portão", r, "Quadro_Perfil", yq0, yq1, folha);
                    Preencher("Folha", ri, yq0, yq1, false);
                    Postigo_(ri, yq0, yq1);
                    b.Caixa("Trilho de piso", Eixo.X, (r.X0, b.X(xd, "Largura + 2 * Sobreposicao")), (yq0, yq1), (Z0, b.Z("Trilho_Altura")), fer);
                    b.SimboloAbertura("Sentido do portão", r, TipoFolha.Correr, Dobradica.Direita, null);
                }
                else
                {
                    var r1 = new RetXZ(b.X(xe, "-Sobreposicao"), b.X("-Folga / 2"), z0, z1);
                    var r2 = new RetXZ(b.X("Folga / 2"), b.X(xd, "Sobreposicao"), z0, z1);
                    var ri1 = b.AnelXZ("Quadro folha 1", r1, "Quadro_Perfil", yq0, yq1, folha);
                    var ri2 = b.AnelXZ("Quadro folha 2", r2, "Quadro_Perfil", yq0, yq1, folha);
                    Preencher("Folha 1", ri1, yq0, yq1, false);
                    Preencher("Folha 2", ri2, yq0, yq1, false);
                    Postigo_(ri1, yq0, yq1);
                    b.Caixa("Trilho de piso", Eixo.X, (b.X(xe, "-(Largura / 2 + 2 * Sobreposicao)"), b.X(xd, "Largura / 2 + 2 * Sobreposicao")), (yq0, yq1),
                        (Z0, b.Z("Trilho_Altura")), fer);
                    b.SimboloAbertura("Sentido da folha 1", r1, TipoFolha.Correr, Dobradica.Esquerda, null);
                    b.SimboloAbertura("Sentido da folha 2", r2, TipoFolha.Correr, Dobradica.Direita, null);
                }
                break;
            }
            case TipoPortao.CorrerSuspenso:
            case TipoPortao.Telescopico:
            {
                b.Comprimento("Sobreposicao", 100, grupo: GrupoParametro.Construcao).Comprimento("Trilho_Altura", 30, grupo: GrupoParametro.Construcao)
                 .Comprimento("Viga_Altura", 160, grupo: GrupoParametro.Construcao, descricao: "Altura da viga/trilho superior.");
                var yw = b.Y("-Parede_Espessura / 2");
                var yq1 = b.Y(yw, "-Folga");
                var yq0 = b.Y(yq1, "-Quadro_Profundidade");
                var fer = Est(SubcategoriaVetra.Ferragem, "Material_Ferragem");
                if (tipo == TipoPortao.CorrerSuspenso)
                {
                    var r = new RetXZ(b.X(xe, "-Sobreposicao"), b.X(xd, "Sobreposicao"), z0, z1);
                    var ri = b.AnelXZ("Quadro do portão", r, "Quadro_Perfil", yq0, yq1, folha);
                    Preencher("Folha", ri, yq0, yq1, false);
                    Postigo_(ri, yq0, yq1);
                    b.Caixa("Trilho superior", Eixo.X, (r.X0, b.X(xd, "Largura + 2 * Sobreposicao")), (b.Y(yq0, "-Quadro_Perfil / 2"), yw), (z1, b.Z(z1, "Viga_Altura")), fer);
                    b.Caixa("Guia de piso", Eixo.Y, (b.X(xe, "-Sobreposicao"), b.X(xe, "Quadro_Perfil")), (b.Y(yq0, "-Quadro_Perfil / 2"), yq0), (Z0, z0), fer);
                    b.SimboloAbertura("Sentido do portão", r, TipoFolha.Correr, Dobradica.Direita, null);
                    b.Meta("Correr", 1, "suspenso", "trilho superior", "sem trilho no piso");
                }
                else
                {
                    var yt1 = b.Y(yq0, "-Folga");
                    var yt0 = b.Y(yt1, "-Quadro_Profundidade");
                    var ra = new RetXZ(b.X(xe, "-Sobreposicao"), b.X("Sobreposicao"), z0, z1);
                    var rb = new RetXZ(b.X("-Sobreposicao"), b.X(xd, "Sobreposicao"), z0, z1);
                    var ria = b.AnelXZ("Quadro folha traseira", ra, "Quadro_Perfil", yt0, yt1, folha);
                    var rib = b.AnelXZ("Quadro folha dianteira", rb, "Quadro_Perfil", yq0, yq1, folha);
                    Preencher("Folha traseira", ria, yt0, yt1, false);
                    Preencher("Folha dianteira", rib, yq0, yq1, false);
                    Postigo_(rib, yq0, yq1);
                    b.Caixa("Trilho duplo de piso", Eixo.X, (ra.X0, b.X(xd, "Largura + 2 * Sobreposicao")), (yt0, yq1), (Z0, b.Z("Trilho_Altura")), fer);
                    b.SimboloAbertura("Sentido da folha traseira", ra, TipoFolha.Correr, Dobradica.Direita, null);
                    b.SimboloAbertura("Sentido da folha dianteira", rb, TipoFolha.Correr, Dobradica.Direita, null);
                    b.Meta("Correr", 2, "telescópico", "duas folhas no mesmo sentido", "pouco espaço lateral");
                }
                break;
            }
            case TipoPortao.PivoCentral:
            {
                b.Comprimento("Pivo_Distancia", 0, "Largura / 2", GrupoParametro.Construcao, descricao: "Eixo do pivô (central).");
                var yq0 = b.Y("-Quadro_Profundidade / 2");
                var yq1 = b.Y("Quadro_Profundidade / 2");
                var r = new RetXZ(b.X(xe, "Folga"), b.X(xd, "-Folga"), z0, z1);
                var ri = b.AnelXZ("Quadro da folha", r, "Quadro_Perfil", yq0, yq1, Est(SubcategoriaVetra.Folha, "Material_Folha", null, true));
                Preencher("Folha", ri, yq0, yq1, true);
                var est = Est(SubcategoriaVetra.Ferragem, "Material_Ferragem", null, true, true);
                var px = (b.X("-Dobradica_Largura / 2"), b.X("Dobradica_Largura / 2"));
                b.Caixa("Pivô inferior", Eixo.Y, px, (yq0, yq1), (Z0, z0), est);
                b.SimboloGiroPlanta("Giro lado A", X0, r.X1, b.Y("0"), true, null);
                b.SimboloGiroPlanta("Giro lado B", X0, r.X0, b.Y("0"), false, null);
                b.SimboloAbertura("Abertura pivotante", r, TipoFolha.PivoVertical, Dobradica.Esquerda, null);
                b.Meta("Pivotante", 1, "pivô central", "eixo central", "moderno");
                break;
            }
            default:
            {
                var n = tipo == TipoPortao.Giro1 ? 1 : 2;
                b.Cobre("Portão de giro (1 ou 2 folhas)");
                var yq0 = b.Y("-Quadro_Profundidade / 2");
                var yq1 = b.Y("Quadro_Profundidade / 2");
                var lims = n == 1
                    ? new[] { (b.X(xe, "Folga"), b.X(xd, "-Folga")) }
                    : new[] { (b.X(xe, "Folga"), b.X("-Folga / 2")), (b.X("Folga / 2"), b.X(xd, "-Folga")) };
                for (var k = 0; k < n; k++)
                {
                    var (a, c) = lims[k];
                    var dob = k == 0 ? Dobradica.Esquerda : Dobradica.Direita;
                    var nomeF = n == 1 ? "Folha" : $"Folha {k + 1}";
                    var r = new RetXZ(a, c, z0, z1);
                    var ri = b.AnelXZ($"Quadro {nomeF}", r, "Quadro_Perfil", yq0, yq1, Est(SubcategoriaVetra.Folha, "Material_Folha", null, true));
                    Preencher(nomeF, ri, yq0, yq1, true);
                    if (n == 2 && k == 0) Postigo_(ri, yq0, yq1);
                    Ferragens(b, nomeF, r, yq0, yq1, dob, true, null, true);
                    var (xh, xt) = dob == Dobradica.Esquerda ? (a, c) : (c, a);
                    b.SimboloGiroPlanta($"Giro {nomeF}", xh, xt, yq0, true, null);
                    b.SimboloAbertura($"Abertura {nomeF}", r, TipoFolha.Giro, dob, null);
                }
                break;
            }
        }
        Muro(b, xe, xd, z1);
        if (tipo is TipoPortao.Giro1 or TipoPortao.PivoCentral) b.TipoMedidas().TipoMedidas(("Largura", 1000));
        else b.TipoMedidas().TipoMedidas(("Largura", 4000)).TipoMedidas(("Altura", 1800));
        return b;
    }

    // ================================================================== giratória

    internal static ReceitaBuilder Giratoria(int alas, string? id = null, string? nome = null, string? descricao = null)
    {
        var b = Base(id ?? $"POR-GRT-{alas}", nome ?? $"Vetra Porta Giratória {alas} Alas", "Porta giratória",
            descricao ?? $"Porta giratória com tambor de vidro curvo e {alas} alas; diâmetro = Largura.", ModeloFamilia.Porta, 2000, 2200);
        b.Comprimento("Tambor_Espessura", 12, grupo: GrupoParametro.Construcao, descricao: "Espessura do vidro curvo do tambor.")
         .Comprimento("Forro_Altura", 200, grupo: GrupoParametro.Construcao, descricao: "Altura da cobertura (dossel) do tambor.")
         .Comprimento("Eixo_Raio", 60, grupo: GrupoParametro.Construcao)
         .Comprimento("Ala_Espessura", 30, grupo: GrupoParametro.Construcao)
         .Comprimento("Ala_Folga", 20, grupo: GrupoParametro.Construcao)
         .Padrao("Guarnicao", 0).Padrao("Fechadura", 0).Padrao("Dobradicas", 0).PadraoTexto("Uso", "Externa")
         .PadraoTexto("Material_Folha", "Vidro").PadraoTexto("Material_Batente", "Aço inox");
        if (id == null) b.Cobre("1.8 Porta giratória", "2, 3 ou 4 alas");
        const string Y0 = Receita.OrigemY;
        var zt = b.Z("Altura");
        var c = new Vertice(X0, Y0);
        // tambor: dois arcos de 90° nas laterais (entradas em ±Y)
        var ro = "Largura / 2";
        var ri = "Largura / 2 - Tambor_Espessura";
        var co = "Largura * sqrt(2) / 4";
        var ci = "(Largura / 2 - Tambor_Espessura) * sqrt(2) / 2";
        foreach (var lado in new[] { -1, 1 })
        {
            var s = lado < 0 ? "-" : "";
            var xo = b.X(s + $"({co})");
            var xi = b.X(s + $"({ci})");
            var yop = b.Y(co);
            var yon = b.Y($"-({co})");
            var yip = b.Y(ci);
            var yin = b.Y($"-({ci})");
            var cont = Contorno.Em(xo, yop);
            b.ArcoPeloCentro(cont, new Vertice(xo, yop), new Vertice(xo, yon), c, ro);
            cont.Linha(xi, yin);
            b.ArcoPeloCentro(cont, new Vertice(xi, yin), new Vertice(xi, yip), c, ri);
            cont.Fechar();
            b.Extrusao(lado < 0 ? "Tambor esquerdo" : "Tambor direito", Eixo.Z, Z0, zt, cont, Est(SubcategoriaVetra.Vidro, "Material_Vidro"));
        }
        // dossel e eixo central
        var xe = b.X("-Largura / 2");
        var xd = b.X("Largura / 2");
        var disco = Contorno.Em(xe, Y0);
        b.ArcoPeloCentro(disco, new Vertice(xe, Y0), new Vertice(xd, Y0), c, ro);
        b.ArcoPeloCentro(disco, new Vertice(xd, Y0), new Vertice(xe, Y0), c, ro);
        b.Extrusao("Dossel", Eixo.Z, zt, b.Z(zt, "Forro_Altura"), disco, Est(SubcategoriaVetra.Moldura, "Material_Batente"));
        var xer = b.X("-Eixo_Raio");
        var xdr = b.X("Eixo_Raio");
        var eixo = Contorno.Em(xer, Y0);
        b.ArcoPeloCentro(eixo, new Vertice(xer, Y0), new Vertice(xdr, Y0), c, "Eixo_Raio");
        b.ArcoPeloCentro(eixo, new Vertice(xdr, Y0), new Vertice(xer, Y0), c, "Eixo_Raio");
        b.Extrusao("Eixo central", Eixo.Z, Z0, zt, eixo, Est(SubcategoriaVetra.Ferragem, "Material_Batente"));

        // alas radiais
        var angulos = alas switch { 2 => new[] { 0, 180 }, 3 => new[] { 90, 210, 330 }, _ => new[] { 0, 90, 180, 270 } };
        var r1 = "Largura / 2 - Tambor_Espessura - Ala_Folga";
        var k = 0;
        foreach (var ang in angulos)
        {
            k++;
            var (cs, sn) = CosSen(ang);
            string Coord(string r, int lado, bool ehX)
            {
                // ponto = r·d + lado·(t/2)·n, com d = (cos, sen) e n = (−sen, cos)
                var t = $"{lado} * Ala_Espessura / 2";
                return ehX ? Canonica($"({r}) * ({cs}) - ({t}) * ({sn})") : Canonica($"({r}) * ({sn}) + ({t}) * ({cs})");
            }
            var pts = new[] { ("Eixo_Raio", -1), (r1, -1), (r1, 1), ("Eixo_Raio", 1) }
                .Select(p => (b.X(Coord(p.Item1, p.Item2, true)), b.Y(Coord(p.Item1, p.Item2, false)))).ToArray();
            b.Extrusao($"Ala {k}", Eixo.Z, b.Z("Folga_Piso"), b.Z(zt, "-Folga"), Contorno.Poligono(pts), Est(SubcategoriaVetra.Folha, "Material_Folha"));
        }
        b.TipoMedidas().TipoMedidas(("Largura", 2400), ("Altura", 2400)).TipoMedidas(("Largura", 1800));
        return b;
    }

    private static (string Cos, string Sen) CosSen(int graus) => graus switch
    {
        0 => ("1", "0"),
        90 => ("0", "1"),
        180 => ("-1", "0"),
        270 => ("0", "-1"),
        210 => ("-sqrt(3) / 2", "-1 / 2"),
        330 => ("sqrt(3) / 2", "-1 / 2"),
        _ => throw new ArgumentOutOfRangeException(nameof(graus)),
    };

    // ================================================================== catálogo de portas

    public static IEnumerable<Receita> Todas()
    {
        // 1.1 giro
        yield return PortaGiro("POR-GIR-1", "Vetra Porta de Giro 1 Folha", "Porta de giro",
                "Porta de abrir com 1 folha (lisa, visor, veneziada, vidro ou almofadada), bandeira opcional. Lado e sentido pelos controles de espelhamento.", 1)
            .Cobre("1.1 Porta de giro (battente)", "1 folha, abre para dentro, direita e esquerda", "1 folha, abre para fora, direita e esquerda",
                "1 folha com bandeira fixa", "1 folha com bandeira basculante", "1 folha com visor de vidro", "1 folha veneziada",
                "Visor, postigo e passa-documento", "Bandeira (fixa e basculante)", "Batente, guarnição e soleira",
                "Corta-fogo: 30, 60 e 90 minutos", "Acústica", "Antipânico (barra de pressão)", "Madeira maciça, MDF, laminado")
            .Construir();
        yield return PortaGiro("POR-GIR-2", "Vetra Porta de Giro 2 Folhas", "Porta de giro",
                "Porta de abrir dupla, folhas iguais ou assimétricas (folha ativa + folha de passagem).", 2)
            .Cobre("2 folhas iguais (abrir duplo)", "2 folhas assimétricas (folha de passagem + folha de ação)", "2 folhas com bandeira").Construir();
        yield return PortaGiro("POR-GIR-3", "Vetra Porta de Giro 3 Folhas", "Porta de giro", "Porta de abrir com 3 folhas.", 3)
            .Cobre("3 folhas e 4 folhas").Construir();
        yield return PortaGiro("POR-GIR-4", "Vetra Porta de Giro 4 Folhas", "Porta de giro", "Porta de abrir com 4 folhas.", 4)
            .Cobre("3 folhas e 4 folhas").Construir();
        yield return PortaGiro("POR-VAI-1", "Vetra Porta Vaivém 1 Folha", "Porta de giro", "Porta de vaivém (balanço) que abre nos dois sentidos.", 1, Giro.Vaivem)
            .Cobre("Porta de vaivém (balanço) simples e dupla").Construir();
        yield return PortaGiro("POR-VAI-2", "Vetra Porta Vaivém 2 Folhas", "Porta de giro", "Porta de vaivém dupla.", 2, Giro.Vaivem)
            .Cobre("Porta de vaivém (balanço) simples e dupla").Construir();
        // 1.2 pivotante
        yield return PortaGiro("POR-PIV", "Vetra Porta Pivotante", "Porta pivotante",
                "Porta pivotante; Pivo_Distancia define pivô excêntrico ou central (metade da folha).", 1, Giro.Pivotante)
            .Cobre("1.2 Porta pivotante", "Pivô central", "Pivô excêntrico (eixo deslocado)").Construir();
        // 1.3 correr
        yield return PortaCorrerNoVao("POR-COR-1", "Vetra Porta de Correr 1 Folha + Fixo", "Porta de correr",
                "Uma folha de correr e um painel fixo dentro do vão.", new[] { new FolhaCorrer(TipoFolha.Fixo, 1), new FolhaCorrer(TipoFolha.Correr, 0) })
            .Cobre("1.3 Porta de correr", "1, 2, 3 e 4 folhas", "Com ou sem caixilho").Construir();
        yield return PortaCorrerNoVao("POR-COR-2", "Vetra Porta de Correr 2 Folhas", "Porta de correr",
                "Duas folhas de correr em trilhos paralelos.", new[] { new FolhaCorrer(TipoFolha.Correr, 1), new FolhaCorrer(TipoFolha.Correr, 0) })
            .Cobre("1, 2, 3 e 4 folhas").Construir();
        yield return PortaCorrerNoVao("POR-COR-3", "Vetra Porta de Correr 3 Folhas", "Porta de correr",
                "Três folhas em três trilhos.", new[] { new FolhaCorrer(TipoFolha.Correr, 2), new FolhaCorrer(TipoFolha.Correr, 1), new FolhaCorrer(TipoFolha.Correr, 0) })
            .Cobre("1, 2, 3 e 4 folhas").Construir();
        yield return PortaCorrerNoVao("POR-COR-4", "Vetra Porta de Correr 4 Folhas", "Porta de correr",
                "Quatro folhas (duas fixas laterais e duas centrais de correr).",
                new[] { new FolhaCorrer(TipoFolha.Fixo, 1), new FolhaCorrer(TipoFolha.Correr, 0), new FolhaCorrer(TipoFolha.Correr, 0), new FolhaCorrer(TipoFolha.Fixo, 1) })
            .Cobre("1, 2, 3 e 4 folhas").Construir();
        yield return PortaCorrerSobrepor("POR-COR-S1", "Vetra Porta de Correr Aparente 1 Folha", "Porta de correr",
                "Folha de correr sobreposta à parede em trilho externo.", 1, ajustes: b => b.Padrao("Tipo_Folha", 1))
            .Cobre("Trilho externo (de sobrepor à parede)").Construir();
        yield return PortaCorrerSobrepor("POR-COR-S2", "Vetra Porta de Correr Aparente 2 Folhas", "Porta de correr",
                "Duas folhas de correr aparentes, abertura central.", 2, ajustes: b => b.Padrao("Tipo_Folha", 1))
            .Cobre("Trilho externo (de sobrepor à parede)").Construir();
        yield return PortaCorrerEmbutida("POR-COR-E1", "Vetra Porta de Correr Embutida 1 Folha", "Porta de correr embutida",
                "Folha que corre para dentro da parede; inclui o vazio do bolsão.", 1)
            .Cobre("1.3 Porta de correr", "Embutida na parede (cavity sliding)", "1.3 Porta de correr embutida", "Simples").Construir();
        yield return PortaCorrerEmbutida("POR-COR-E2", "Vetra Porta de Correr Embutida 2 Folhas", "Porta de correr embutida",
                "Duas folhas embutidas, abertura central.", 2)
            .Cobre("Dupla").Construir();
        // 1.4 sanfonada
        yield return Sanfonada().Construir();
        // 1.5 porta-janela / balcão
        yield return PortaGiro("POR-BAL-G1", "Vetra Porta Balcão de Giro 1 Folha", "Porta-janela / balcão",
                "Porta-janela de giro com vidro e bandeira.", 1,
                ajustes: b => b.Padrao("Tipo_Folha", 4).Padrao("Bandeira", 1).Padrao("Visor_Base", 800).Padrao("Visor_Altura", 500).PadraoTexto("Material_Folha", "Alumínio anodizado")
                    .PadraoTexto("Material_Batente", "Alumínio anodizado").PadraoTexto("Uso", "Externa"))
            .Cobre("1.5 Porta-janela, porta de sacada e de balcão", "Giro: 1 ou 2 folhas", "Com bandeira").Construir();
        yield return PortaGiro("POR-BAL-G2", "Vetra Porta Balcão de Giro 2 Folhas", "Porta-janela / balcão",
                "Porta-janela de giro dupla com vidro e bandeira.", 2,
                ajustes: b => b.Padrao("Tipo_Folha", 4).Padrao("Bandeira", 1).Padrao("Visor_Base", 800).Padrao("Visor_Altura", 500).PadraoTexto("Material_Folha", "Alumínio anodizado")
                    .PadraoTexto("Material_Batente", "Alumínio anodizado").PadraoTexto("Uso", "Externa"))
            .Cobre("Giro: 1 ou 2 folhas").Construir();
        yield return PortaCorrerNoVao("POR-BAL-C1", "Vetra Porta Balcão de Correr 1 Folha", "Porta-janela / balcão",
                "Porta de sacada com uma folha de correr e um fixo de vidro.", new[] { new FolhaCorrer(TipoFolha.Fixo, 1), new FolhaCorrer(TipoFolha.Correr, 0) },
                ajustes: b => b.Padrao("Bandeira", 1).Padrao("Visor_Base", 800).Padrao("Visor_Altura", 500).PadraoTexto("Material_Folha", "Alumínio anodizado").PadraoTexto("Material_Batente", "Alumínio anodizado")
                    .PadraoTexto("Uso", "Externa"))
            .Cobre("Correr: 1 ou 2 folhas").Construir();
        yield return PortaCorrerNoVao("POR-BAL-C2", "Vetra Porta Balcão de Correr 2 Folhas", "Porta-janela / balcão",
                "Porta de sacada com duas folhas de correr de vidro.", new[] { new FolhaCorrer(TipoFolha.Correr, 1), new FolhaCorrer(TipoFolha.Correr, 0) },
                ajustes: b => b.Padrao("Bandeira", 1).Padrao("Visor_Base", 800).Padrao("Visor_Altura", 500).PadraoTexto("Material_Folha", "Alumínio anodizado").PadraoTexto("Material_Batente", "Alumínio anodizado")
                    .PadraoTexto("Uso", "Externa"))
            .Cobre("Correr: 1 ou 2 folhas").Construir();
        // 1.6 vidro
        yield return VidroTemperado("POR-VID-1", "Vetra Porta de Vidro Temperado 1 Folha", "Porta de vidro temperado sem caixilho, com ferragens de fixação.", 1, false)
            .Cobre("1.6 Porta de vidro", "Sem caixilho (frameless), temperado, 1 ou 2 folhas").Construir();
        yield return VidroTemperado("POR-VID-2", "Vetra Porta de Vidro Temperado 2 Folhas", "Porta de vidro temperado dupla.", 2, false)
            .Cobre("Sem caixilho (frameless), temperado, 1 ou 2 folhas").Construir();
        yield return VidroTemperado("POR-VID-PP", "Vetra Porta de Vidro com Pivô de Piso", "Porta de vidro temperado com mola de piso (pivô).", 1, true)
            .Cobre("Com pivô de piso").Construir();
        yield return PortaGiro("POR-VID-C1", "Vetra Porta de Vidro com Caixilho 1 Folha", "Porta de vidro",
                "Folha de vidro em caixilho de alumínio.", 1,
                ajustes: b => b.Padrao("Tipo_Folha", 4).Padrao("Montante_Folha", 60).PadraoTexto("Material_Folha", "Alumínio anodizado")
                    .PadraoTexto("Material_Batente", "Alumínio anodizado").Padrao("Guarnicao", 0))
            .Cobre("Com caixilho de alumínio").Construir();
        yield return PortaGiro("POR-VID-C2", "Vetra Porta de Vidro com Caixilho 2 Folhas", "Porta de vidro",
                "Duas folhas de vidro em caixilho de alumínio.", 2,
                ajustes: b => b.Padrao("Tipo_Folha", 4).Padrao("Montante_Folha", 60).PadraoTexto("Material_Folha", "Alumínio anodizado")
                    .PadraoTexto("Material_Batente", "Alumínio anodizado").Padrao("Guarnicao", 0))
            .Cobre("Com caixilho de alumínio").Construir();
        // 1.7 garagem
        yield return PortaGaragem("POR-GAR-ENR", "Vetra Porta de Enrolar", "Porta de garagem / enrolar", "Porta de enrolar com guias, caixa do rolo e cortina de lâminas.", Garagem.Enrolar)
            .Cobre("1.7 Porta de enrolar, seccional e basculante (garagem)").Construir();
        yield return PortaGaragem("POR-GAR-SEC", "Vetra Porta Seccional", "Porta de garagem / enrolar", "Porta seccional de painéis articulados com trilhos de teto.", Garagem.Seccional)
            .Construir();
        yield return PortaGaragem("POR-GAR-BAS", "Vetra Porta Basculante", "Porta de garagem / enrolar", "Porta basculante de painel único com contrapesos.", Garagem.Basculante)
            .Construir();
        // 1.8 giratória
        yield return Giratoria(2).Construir();
        yield return Giratoria(3).Construir();
        yield return Giratoria(4).Construir();
        // 1.9 automática e elevador
        yield return PortaCorrerSobrepor("POR-AUT-C1", "Vetra Porta Automática de Correr 1 Folha", "Porta automática",
                "Porta automática de correr com operador e sensor.", 1, automatica: true)
            .Cobre("1.9 Porta automática e de elevador", "Automática de correr (sensor)").Construir();
        yield return PortaCorrerSobrepor("POR-AUT-C2", "Vetra Porta Automática de Correr 2 Folhas", "Porta automática",
                "Porta automática de correr, abertura central.", 2, automatica: true)
            .Cobre("Automática de correr (sensor)").Construir();
        yield return PortaGiro("POR-AUT-G1", "Vetra Porta Automática de Giro 1 Folha", "Porta automática",
                "Porta de giro com operador automático e sensor.", 1, ajustes: Operador)
            .Cobre("Automática de giro (sensor)").Construir();
        yield return PortaGiro("POR-AUT-G2", "Vetra Porta Automática de Giro 2 Folhas", "Porta automática",
                "Porta de giro dupla com operador automático e sensor.", 2, ajustes: Operador)
            .Cobre("Automática de giro (sensor)").Construir();
        yield return PortaCorrerNoVao("POR-ELE-C", "Vetra Porta de Elevador Central", "Porta de elevador",
                "Porta de elevador de abertura central (duas folhas).", new[] { new FolhaCorrer(TipoFolha.Correr, 0), new FolhaCorrer(TipoFolha.Correr, 0) },
                ajustes: Elevador)
            .Cobre("Porta de elevador de correr central").Construir();
        yield return PortaCorrerNoVao("POR-ELE-L", "Vetra Porta de Elevador Lateral", "Porta de elevador",
                "Porta de elevador de abertura lateral (telescópica, duas folhas).", new[] { new FolhaCorrer(TipoFolha.Correr, 1), new FolhaCorrer(TipoFolha.Correr, 0) },
                ajustes: b => { Elevador(b); b.Padrao("Transpasse", 30); })
            .Cobre("Porta de elevador de correr lateral").Construir();
        // 1.10 segurança
        yield return PortaGiro("POR-SEG-BLI", "Vetra Porta Blindada", "Porta de segurança", "Porta blindada com folha e batente de aço reforçados.", 1,
                ajustes: b => b.Padrao("Folha_Espessura", 70).Padrao("Batente_Face", 60).Padrao("Batente_Prof", 180).Padrao("Dobradica_Altura", 140)
                    .PadraoTexto("Material_Folha", "Aço").PadraoTexto("Material_Batente", "Aço").PadraoTexto("Uso", "Externa").Padrao("Largura", 900))
            .Cobre("1.10 Porta de segurança", "Porta blindada").Construir();
        yield return PortaGiro("POR-SEG-COF", "Vetra Porta de Cofre", "Porta de segurança", "Porta de cofre com folha maciça de aço e dobradiças reforçadas.", 1,
                ajustes: b => b.Padrao("Folha_Espessura", 150).Padrao("Batente_Face", 100).Padrao("Batente_Prof", 300).Padrao("Dobradica_Altura", 200)
                    .Padrao("Dobradica_Largura", 80).Padrao("Puxador_Comprimento", 250).Padrao("Puxador_Secao", 60).Padrao("Guarnicao", 0)
                    .PadraoTexto("Material_Folha", "Aço").PadraoTexto("Material_Batente", "Aço").PadraoTexto("Uso", "Cofre").Padrao("Largura", 1000))
            .Cobre("Porta de cofre").Construir();
        // 1.11 portões
        yield return Portao("POR-PTA-COR", "Vetra Portão de Correr", "Portão de correr com quadro e barras, trilho de piso.", TipoPortao.Correr)
            .Cobre("1.11 Portões (categoria Doors ou Generic Models, conforme o caso)", "Ferro (portões)").Construir();
        yield return Portao("POR-PTA-G1", "Vetra Portão de Giro 1 Folha", "Portão de giro de uma folha.", TipoPortao.Giro1).Construir();
        yield return Portao("POR-PTA-G2", "Vetra Portão de Giro 2 Folhas", "Portão de giro de duas folhas.", TipoPortao.Giro2).Construir();
        yield return PortaGaragem("POR-PTA-BAS", "Vetra Portão Basculante", "Portões", "Portão basculante com quadro e barras.", Garagem.Basculante, portao: true)
            .Construir();
        yield return PortaGaragem("POR-PTA-ENR", "Vetra Portão de Enrolar", "Portões", "Portão de enrolar de lâminas de aço.", Garagem.Enrolar)
            .Cobre("Portão de enrolar").Construir();
        // 1.12 técnica
        yield return PortaGiro("POR-TEC", "Vetra Porta Técnica", "Porta técnica / de serviço",
                "Porta de acesso técnico (shafts, quadros), metálica e veneziada por padrão.", 1,
                ajustes: b => b.Padrao("Largura", 700).Padrao("Tipo_Folha", 3).Padrao("Guarnicao", 0)
                    .PadraoTexto("Material_Folha", "Aço pintado").PadraoTexto("Material_Batente", "Aço pintado").PadraoTexto("Uso", "Técnica"))
            .Cobre("Técnica e de serviço", "Veneziada", "Aço", "Alumínio", "PVC", "Vidro", "Fibra de vidro", "1.13 Materiais de portas",
                "1.12 Funções e acessórios aplicáveis às portas")
            .Construir();
    }

    private static void Operador(ReceitaBuilder b)
    {
        b.SimNao("Operador", true, "Operador automático sobre a porta.")
         .SimNao("Sensor", true)
         .Comprimento("Operador_Altura", 120, grupo: GrupoParametro.Construcao)
         .Comprimento("Operador_Profundidade", 130, grupo: GrupoParametro.Construcao)
         .Padrao("Tipo_Folha", 4).PadraoTexto("Material_Folha", "Alumínio anodizado").PadraoTexto("Material_Batente", "Alumínio anodizado");
        var xe = b.X("-Largura / 2");
        var xd = b.X("Largura / 2");
        var zt = b.Z("Altura");
        var ya = b.Y("-Batente_Prof / 2");
        var yo = b.Y(ya, "-Operador_Profundidade");
        b.Caixa("Operador automático", Eixo.X, (xe, xd), (yo, ya), (zt, b.Z(zt, "Operador_Altura")), Est(SubcategoriaVetra.Ferragem, "Material_Ferragem", "Operador"));
        var xs = b.X("-Operador_Altura");
        b.Caixa("Sensor de presença", Eixo.X, (xs, b.X("Operador_Altura")), (b.Y(yo, "-Puxador_Secao"), yo), (zt, b.Z(zt, "Operador_Altura / 2")),
            Est(SubcategoriaVetra.Acessorio, "Material_Ferragem", "and(Operador, Sensor)", fino: true));
    }

    private static void Elevador(ReceitaBuilder b)
    {
        b.Padrao("Batente_Face", 100).Padrao("Batente_Prof", 160).Padrao("Transpasse", 0).Padrao("Tipo_Folha", 1).Padrao("Fechadura", 0)
         .Padrao("Guarnicao", 0).Padrao("Soleira", 1).Padrao("Largura", 900)
         .PadraoTexto("Material_Folha", "Aço inox").PadraoTexto("Material_Batente", "Aço inox").PadraoTexto("Uso", "Elevador");
    }
}
