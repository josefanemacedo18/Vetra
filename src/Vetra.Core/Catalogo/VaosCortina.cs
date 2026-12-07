using Vetra.Core.Construcao;
using Vetra.Core.Modelo;
using static Vetra.Core.Construcao.Pecas;

namespace Vetra.Core.Catalogo;

/// <summary>
/// Vãos desenhados como parede cortina: cada receita é um painel de parede cortina (categoria Painéis de parede cortina,
/// não Portas nem Janelas) e o comando Vetra › Vão na parede cria tipos de parede cortina que se embutem
/// automaticamente na parede hospedeira, sem grades nem montantes. O vão é desenhado com a ferramenta Parede:
/// o comprimento é a largura do vão, a altura desconectada é a altura e o deslocamento da base é o peitoril.
/// O painel acompanha a largura e a altura e acrescenta requadro, peitoril, soleira, guarnições, arcos, derrame,
/// cantos arredondados, fundo de nicho, bancada ou elementos vazados.
/// </summary>
public static class VaosCortina
{
    public const string Grupo = "Vão de parede (parede cortina)";
    private const string Z0 = Receita.OrigemZ;
    private const string X0 = Receita.OrigemX;

    /// <summary>Espessuras de parede usuais (mm): um tipo da família e um tipo de parede cortina para cada.</summary>
    public static readonly double[] Espessuras = { 115, 140, 150, 190, 250 };

    public static string NomeEspessura(double mm) => $"Parede {mm / 10:0.#} cm".Replace('.', ',');

    internal static ReceitaBuilder Base(string id, string nome, string descricao, double altura = 2100)
    {
        var b = new ReceitaBuilder(id, nome, CategoriaVetra.Vao, ModeloFamilia.PainelCortina, Grupo, descricao);
        b.Comprimento("Largura", 1000, embutido: Embutido.Largura, instancia: true, min: 100, descricao: "Largura do vão = comprimento da parede cortina desenhada.")
         .Comprimento("Altura", altura, embutido: Embutido.Altura, instancia: true, min: 100, descricao: "Altura do vão = altura da parede cortina desenhada.")
         .Comprimento("Parede_Espessura", 150, coluna: true, min: 50, max: 600, descricao: "Espessura da parede hospedeira (um tipo por espessura).")
         .SimNao("Requadro", false, "Revestimento das faces do vão (reboco, gesso, pedra ou madeira). Desligado: recorte puro na parede.")
         .Comprimento("Requadro_Espessura", 20, grupo: GrupoParametro.Construcao, min: 1)
         .Material("Material_Requadro", "Reboco")
         .Material("Material_Parede", "Alvenaria", "Preenchimento com o material da parede (arcos, derrames, fundos de nicho).")
         .Texto("Uso", "Vão").Texto("Fabricante", "").Texto("Modelo", "");
        b.DadosBim("", "");
        b.Meta("Vão (sem folha)", 0, "vão", "abertura", "recorte", "parede cortina", "embutido");
        return b;
    }

    /// <summary>Um tipo para cada espessura usual de parede.</summary>
    internal static Receita Tipos(ReceitaBuilder b)
    {
        b.Receita.Tipos.Clear();
        foreach (var e in Espessuras) b.Tipo(NomeEspessura(e), ("Parede_Espessura", e));
        // o primeiro tipo é o padrão: parede de 15 cm
        var i = b.Receita.Tipos.FindIndex(t => t.Valores["Parede_Espessura"] == 150);
        if (i > 0) (b.Receita.Tipos[0], b.Receita.Tipos[i]) = (b.Receita.Tipos[i], b.Receita.Tipos[0]);
        return b.Construir();
    }

    private sealed record Q(string Xe, string Xd, string Zt, string Ya, string Yb, string Xei, string Xdi, string Zti, string Z0i);

    private static Q Planos(ReceitaBuilder b)
    {
        var xe = b.X("-Largura / 2");
        var xd = b.X("Largura / 2");
        var zt = b.Z("Altura");
        var e = "Requadro_Espessura";
        return new Q(xe, xd, zt, b.Y("-Parede_Espessura / 2"), b.Y("Parede_Espessura / 2"),
            b.X(xe, e), b.X(xd, "-" + e), b.Z(zt, "-" + e), b.Z(e));
    }

    private static EstiloForma Req(string? extra = null) => Est(SubcategoriaVetra.Guarnicao, "Material_Requadro", Expressoes.Expressao.E("Requadro", extra));
    private static EstiloForma Parede(string? vis = null) => Est(SubcategoriaVetra.Estrutura, "Material_Parede", vis);

    /// <summary>Requadro reto: ombreiras, testeira e (sem soleira) a face inferior.</summary>
    private static void RequadroReto(ReceitaBuilder b, Q q, string? visBase, string? y0 = null)
    {
        var ya = y0 ?? q.Ya;
        b.Caixa("Requadro ombreira esquerda", Eixo.Y, (q.Xe, q.Xei), (ya, q.Yb), (Z0, q.Zti), Req());
        b.Caixa("Requadro ombreira direita", Eixo.Y, (q.Xdi, q.Xd), (ya, q.Yb), (Z0, q.Zti), Req());
        b.Caixa("Requadro testeira", Eixo.Y, (q.Xe, q.Xd), (ya, q.Yb), (q.Zti, q.Zt), Req());
        if (visBase != "nunca") b.Caixa("Requadro inferior", Eixo.Y, (q.Xei, q.Xdi), (ya, q.Yb), (Z0, q.Z0i), Req(visBase));
    }

    /// <summary>Guarnições (alizares) nas duas faces da parede, contornando o vão.</summary>
    private static void Guarnicoes(ReceitaBuilder b, Q q, bool base_)
    {
        if (!b.Tem("Guarnicao"))
            b.SimNao("Guarnicao", false, "Guarnições (alizares) nas duas faces da parede.")
             .Comprimento("Guarnicao_Largura", 60, grupo: GrupoParametro.Construcao)
             .Comprimento("Guarnicao_Espessura", 12, grupo: GrupoParametro.Construcao)
             .Material("Material_Guarnicao", "Madeira");
        var est = Est(SubcategoriaVetra.Guarnicao, "Material_Guarnicao", "Guarnicao");
        var xe0 = b.X(q.Xe, "-Guarnicao_Largura");
        var xd1 = b.X(q.Xd, "Guarnicao_Largura");
        var zt1 = b.Z(q.Zt, "Guarnicao_Largura");
        var zb0 = b.Z("-Guarnicao_Largura");
        foreach (var (lado, y0, y1) in new[] { ("interna", b.Y(q.Ya, "-Guarnicao_Espessura"), q.Ya), ("externa", q.Yb, b.Y(q.Yb, "Guarnicao_Espessura")) })
        {
            var zb = base_ ? zb0 : Z0;
            b.Caixa($"Guarnição {lado} esquerda", Eixo.Y, (xe0, q.Xe), (y0, y1), (zb, zt1), est);
            b.Caixa($"Guarnição {lado} direita", Eixo.Y, (q.Xd, xd1), (y0, y1), (zb, zt1), est);
            b.Caixa($"Guarnição {lado} superior", Eixo.Y, (q.Xe, q.Xd), (y0, y1), (q.Zt, zt1), est);
            if (base_) b.Caixa($"Guarnição {lado} inferior", Eixo.Y, (q.Xe, q.Xd), (y0, y1), (zb0, Z0), est);
        }
    }

    /// <summary>Peitoril de pedra com pingadeira (avança para fora e um pouco para dentro).</summary>
    private static void Peitoril(ReceitaBuilder b, Q q, bool padrao)
    {
        b.SimNao("Peitoril_Pedra", padrao, "Peitoril de pedra com pingadeira na base do vão.")
         .Comprimento("Peitoril_Espessura", 30, grupo: GrupoParametro.Construcao, min: 10)
         .Comprimento("Peitoril_Projecao", 40, grupo: GrupoParametro.Construcao, min: 1, descricao: "Quanto o peitoril avança além da face externa.")
         .Material("Material_Peitoril", "Granito");
        var est = Est(SubcategoriaVetra.Peitoril, "Material_Peitoril", "Peitoril_Pedra");
        var zp = b.Z("Peitoril_Espessura");
        b.Caixa("Peitoril", Eixo.Y, (q.Xe, q.Xd), (b.Y(q.Ya, "-15mm"), b.Y(q.Yb, "Peitoril_Projecao")), (Z0, zp), est);
        // pingadeira: friso sob a parte que avança, afastado 15 mm da face
        b.Caixa("Peitoril pingadeira", Eixo.Y, (q.Xe, q.Xd), (b.Y(q.Yb, "15mm"), b.Y(q.Yb, "Peitoril_Projecao - 10mm")), (b.Z("-8mm"), Z0), est);
    }

    private static void Soleira(ReceitaBuilder b, Q q, bool padrao)
    {
        b.SimNao("Soleira", padrao, "Soleira de pedra no piso do vão.")
         .Comprimento("Soleira_Espessura", 20, grupo: GrupoParametro.Construcao, min: 5)
         .Material("Material_Soleira", "Granito");
        b.Caixa("Soleira", Eixo.Y, (q.Xe, q.Xd), (q.Ya, q.Yb), (Z0, b.Z("Soleira_Espessura")), Est(SubcategoriaVetra.Peitoril, "Material_Soleira", "Soleira"));
    }

    // =================================================================== retangulares

    private static Receita Retangular(string id, string nome, string descricao, bool passagem, bool peitoril, bool guarnicao, double altura, params string[] cobre)
    {
        var b = Base(id, nome, descricao, altura);
        var q = Planos(b);
        // sem soleira nem peitoril, o vão de janela tem requadro também embaixo
        if (passagem) Soleira(b, q, true);
        else Peitoril(b, q, peitoril);
        RequadroReto(b, q, passagem ? "not(Soleira)" : "not(Peitoril_Pedra)");
        Guarnicoes(b, q, !passagem);
        if (guarnicao) b.Padrao("Guarnicao", 1);
        b.Meta("Vão (sem folha)", 0, passagem ? "passagem" : "janela", "retangular");
        b.Cobre(cobre);
        return Tipos(b);
    }

    // =================================================================== arcos

    internal enum Arco { Pleno, Abatido, Ogival }

    /// <summary>Vão com topo em arco: os cantos de cima são preenchidos com o material da parede; requadro acompanha o arco.</summary>
    private static Receita EmArco(string id, string nome, string descricao, Arco arco, bool passagem, double altura, params string[] cobre)
    {
        var b = Base(id, nome, descricao, altura);
        if (arco == Arco.Abatido)
            b.Comprimento("Flecha", 300, coluna: false, min: 50, descricao: "Altura do arco abatido.")
             .Comprimento("Raio_Arco", 0, "(Largura ^ 2 / 4 + Flecha ^ 2) / (2 * Flecha)", GrupoParametro.Construcao);
        var q = Planos(b);
        var e = "Requadro_Espessura";
        var (raio, zs, centroE, centroD) = arco switch
        {
            Arco.Pleno => ("Largura / 2", b.Z("Altura - Largura / 2"), (X0, "zs"), (X0, "zs")),
            Arco.Abatido => ("Raio_Arco", b.Z("Altura - Flecha"), (X0, "zc"), (X0, "zc")),
            _ => ("Largura", b.Z("Altura - Largura * sqrt(3) / 2"), ("xd", "zs"), ("xe", "zs")),
        };
        string P(string n) => n switch { "zs" => zs, "zc" => b.Z("Altura - Raio_Arco"), "xd" => q.Xd, "xe" => q.Xe, _ => n };
        var cE = new Vertice(P(centroE.Item1), P(centroE.Item2));
        var cD = new Vertice(P(centroD.Item1), P(centroD.Item2));
        var topo = new Vertice(X0, q.Zt);

        // cantos de alvenaria: lado reto, topo e arco
        var esq = Contorno.Em(q.Xe, zs).Linha(q.Xe, q.Zt).Linha(X0, q.Zt);
        b.ArcoPeloCentro(esq, topo, new Vertice(q.Xe, zs), cE, raio);
        b.Extrusao("Arco canto esquerdo", Eixo.Y, q.Ya, q.Yb, esq.Fechar(), Parede());
        var dir = Contorno.Em(X0, q.Zt).Linha(q.Xd, q.Zt).Linha(q.Xd, zs);
        b.ArcoPeloCentro(dir, new Vertice(q.Xd, zs), topo, cD, raio);
        b.Extrusao("Arco canto direito", Eixo.Y, q.Ya, q.Yb, dir.Fechar(), Parede());

        // requadro do arco: faixa entre o arco externo e um arco concêntrico mais curto (raio − espessura)
        var raioI = $"{raio} - {e}";
        var (zsI, zTopoI) = arco switch
        {
            Arco.Pleno => (zs, b.Z(q.Zt, "-" + e)),
            Arco.Abatido => (b.Z($"Altura - Raio_Arco + sqrt((Raio_Arco - {e}) ^ 2 - (Largura / 2 - {e}) ^ 2)"), b.Z(q.Zt, "-" + e)),
            _ => (zs, b.Z($"Altura - Largura * sqrt(3) / 2 + sqrt((Largura - {e}) ^ 2 - Largura ^ 2 / 4)")),
        };
        var topoI = new Vertice(X0, zTopoI);
        var faixaE = Contorno.Em(q.Xe, zs);
        b.ArcoPeloCentro(faixaE, new Vertice(q.Xe, zs), topo, cE, raio);
        faixaE.Linha(X0, zTopoI);
        b.ArcoPeloCentro(faixaE, topoI, new Vertice(q.Xei, zsI), cE, raioI);
        b.Extrusao("Requadro arco esquerdo", Eixo.Y, q.Ya, q.Yb, faixaE.Fechar(), Req());
        var faixaD = Contorno.Em(X0, q.Zt);
        b.ArcoPeloCentro(faixaD, topo, new Vertice(q.Xd, zs), cD, raio);
        faixaD.Linha(q.Xdi, zsI);
        b.ArcoPeloCentro(faixaD, new Vertice(q.Xdi, zsI), topoI, cD, raioI);
        b.Extrusao("Requadro arco direito", Eixo.Y, q.Ya, q.Yb, faixaD.Fechar(), Req());

        // ombreiras até o início do arco
        b.Caixa("Requadro ombreira esquerda", Eixo.Y, (q.Xe, q.Xei), (q.Ya, q.Yb), (Z0, zs), Req());
        b.Caixa("Requadro ombreira direita", Eixo.Y, (q.Xdi, q.Xd), (q.Ya, q.Yb), (Z0, zs), Req());
        if (passagem) Soleira(b, q, false);
        else
        {
            Peitoril(b, q, false);
            b.Caixa("Requadro inferior", Eixo.Y, (q.Xei, q.Xdi), (q.Ya, q.Yb), (Z0, q.Z0i), Req("not(Peitoril_Pedra)"));
        }
        b.Meta("Vão (sem folha)", 0, passagem ? "passagem" : "janela", "arco", arco.ToString().ToLowerInvariant());
        b.Cobre(cobre);
        return Tipos(b);
    }

    // =================================================================== óculo

    private static Receita Oculo()
    {
        var b = Base("VAO-CT-OCU", "Vetra Vão Circular (Óculo) em Parede Cortina",
            "Óculo: a parede cortina recorta um quadrado e o painel devolve a alvenaria em volta do círculo. Desenhe com altura igual à largura.", 800);
        b.Padrao("Largura", 800);
        b.Comprimento("Oculo_Margem", 30, grupo: GrupoParametro.Construcao, min: 1, descricao: "Folga entre o círculo e o recorte quadrado.")
         .Comprimento("Oculo_Raio", 0, "Largura / 2 - Oculo_Margem", GrupoParametro.Construcao);
        var q = Planos(b);
        var zc = b.Z("Altura / 2");
        Contorno Circulo(string raio)
        {
            var u0 = b.X("-(" + raio + ")");
            var u1 = b.X(raio);
            return Contorno.Em(u0, zc).Arco(u1, zc, raio, LadoArco.Esquerda).Arco(u0, zc, raio, LadoArco.Esquerda);
        }
        b.Extrusao("Alvenaria em volta do óculo", Eixo.Y, q.Ya, q.Yb, Contorno.Retangulo(q.Xe, q.Xd, Z0, q.Zt), Parede(), Circulo("Oculo_Raio"));
        b.Extrusao("Requadro do óculo", Eixo.Y, q.Ya, q.Yb, Circulo("Oculo_Raio"), Req(), Circulo("Oculo_Raio - Requadro_Espessura"));
        b.Meta("Vão (sem folha)", 0, "óculo", "circular", "redondo");
        b.Cobre("Óculo (vão circular)");
        return Tipos(b);
    }

    // =================================================================== derrame, cantos, nichos, bancada

    private static Receita Derrame()
    {
        var b = Base("VAO-CT-DER", "Vetra Vão com Derrame (Ombreiras Chanfradas)",
            "Ombreiras chanfradas (derrame): o vão abre mais na face interna, comum em paredes grossas e casas históricas.", 1500);
        b.Comprimento("Derrame", 120, grupo: GrupoParametro.Construcao, min: 10, descricao: "Recuo da ombreira na face externa em relação à interna.");
        var q = Planos(b);
        var est = Parede();
        // triângulos em planta nas duas ombreiras (estreitam o vão na face externa)
        b.Extrusao("Derrame esquerdo", Eixo.Z, Z0, q.Zt, Contorno.Poligono((q.Xe, q.Ya), (q.Xe, q.Yb), (b.X(q.Xe, "Derrame"), q.Yb)), est);
        b.Extrusao("Derrame direito", Eixo.Z, Z0, q.Zt, Contorno.Poligono((q.Xd, q.Ya), (b.X(q.Xd, "-Derrame"), q.Yb), (q.Xd, q.Yb)), est);
        b.Caixa("Requadro testeira", Eixo.Y, (q.Xe, q.Xd), (q.Ya, q.Yb), (q.Zti, q.Zt), Req());
        Peitoril(b, q, true);
        b.Meta("Vão (sem folha)", 0, "derrame", "chanfro", "histórico", "colonial");
        b.Cobre("Vão com derrame (ombreiras chanfradas)");
        return Tipos(b);
    }

    private static Receita CantosArredondados()
    {
        var b = Base("VAO-CT-ARR", "Vetra Vão com Cantos Arredondados",
            "Vão contemporâneo com os quatro cantos arredondados (raio paramétrico).", 1200);
        b.Comprimento("Raio_Canto", 150, grupo: GrupoParametro.Construcao, min: 20, descricao: "Raio dos cantos.")
         .SimNao("Cantos_Inferiores", true, "Arredonda também os cantos de baixo (desligue nas passagens).", grupo: GrupoParametro.Construcao);
        var q = Planos(b);
        void Canto(string nome, string xCanto, string zCanto, string sx, string sz, string? vis)
        {
            var xr = b.X(xCanto, sx + "Raio_Canto");
            var zr = b.Z(zCanto, sz + "Raio_Canto");
            var c = Contorno.Em(xCanto, zr).Linha(xCanto, zCanto).Linha(xr, zCanto);
            b.ArcoPeloCentro(c, new Vertice(xr, zCanto), new Vertice(xCanto, zr), new Vertice(xr, zr), "Raio_Canto");
            b.Extrusao(nome, Eixo.Y, q.Ya, q.Yb, c.Fechar(), Parede(vis));
        }
        Canto("Canto superior esquerdo", q.Xe, q.Zt, "", "-", null);
        Canto("Canto superior direito", q.Xd, q.Zt, "-", "-", null);
        Canto("Canto inferior esquerdo", q.Xe, Z0, "", "", "Cantos_Inferiores");
        Canto("Canto inferior direito", q.Xd, Z0, "-", "", "Cantos_Inferiores");
        b.Meta("Vão (sem folha)", 0, "cantos arredondados", "contemporâneo", "orgânico");
        b.Cobre("Vão com cantos arredondados");
        return Tipos(b);
    }

    /// <summary>Recorte poligonal: devolve a parede nos triângulos de canto (topo inclinado, empena, losango).</summary>
    private static Receita Poligonal(string id, string nome, string descricao, string forma, double altura, params string[] cobre)
    {
        var b = Base(id, nome, descricao, altura);
        var q = Planos(b);
        void Tri(string n, (string, string) a, (string, string) c, (string, string) d) =>
            b.Extrusao(n, Eixo.Y, q.Ya, q.Yb, Contorno.Poligono(a, c, d), Parede());
        switch (forma)
        {
            case "inclinado":
            {
                b.Comprimento("Desnivel_Topo", 400, grupo: GrupoParametro.Construcao, min: 20, descricao: "Diferença de altura entre os dois lados do topo.");
                var zs = b.Z("Altura - Desnivel_Topo");
                Tri("Canto do topo inclinado", (q.Xe, zs), (q.Xe, q.Zt), (q.Xd, q.Zt));
                b.Meta("Vão (sem folha)", 0, "topo inclinado", "trapézio", "água-furtada");
                break;
            }
            case "empena":
            {
                b.Comprimento("Empena_Altura", 400, grupo: GrupoParametro.Construcao, min: 20, descricao: "Altura do triângulo do topo.");
                var zs = b.Z("Altura - Empena_Altura");
                Tri("Empena esquerda", (q.Xe, zs), (q.Xe, q.Zt), (X0, q.Zt));
                Tri("Empena direita", (X0, q.Zt), (q.Xd, q.Zt), (q.Xd, zs));
                b.Meta("Vão (sem folha)", 0, "empena", "triangular", "frontão", "pentagonal");
                break;
            }
            default:
            {
                var zm = b.Z("Altura / 2");
                Tri("Losango canto superior esquerdo", (q.Xe, zm), (q.Xe, q.Zt), (X0, q.Zt));
                Tri("Losango canto superior direito", (X0, q.Zt), (q.Xd, q.Zt), (q.Xd, zm));
                Tri("Losango canto inferior direito", (q.Xd, zm), (q.Xd, Z0), (X0, Z0));
                Tri("Losango canto inferior esquerdo", (X0, Z0), (q.Xe, Z0), (q.Xe, zm));
                b.Meta("Vão (sem folha)", 0, "losango", "diamante", "decorativo");
                break;
            }
        }
        b.Cobre(cobre);
        return Tipos(b);
    }

    private static Receita Nicho(bool arco)
    {
        var b = Base(arco ? "VAO-CT-NIA" : "VAO-CT-NIC", arco ? "Vetra Nicho em Arco (Parede Cortina)" : "Vetra Nicho Retangular (Parede Cortina)",
            "Nicho: a parede cortina recorta a parede e o painel devolve o fundo, com profundidade e prateleiras paramétricas. Desenhe com o deslocamento da base na altura do nicho.", 600);
        b.Padrao("Largura", 600);
        b.Comprimento("Nicho_Profundidade", 100, grupo: GrupoParametro.Construcao, min: 20, descricao: "Profundidade do nicho (menor que a parede).")
         .Inteiro("Prateleiras", 0, 0, 3, "Quantidade de prateleiras de vidro.")
         .Material("Material_Prateleira", "Vidro");
        var q = Planos(b);
        var yf = b.Y(q.Yb, "-Nicho_Profundidade");
        b.Caixa("Fundo do nicho", Eixo.Y, (q.Xe, q.Xd), (q.Ya, yf), (Z0, q.Zt), Parede());
        if (arco)
        {
            var zs = b.Z("Altura - Largura / 2");
            var topo = new Vertice(X0, q.Zt);
            var centro = new Vertice(X0, zs);
            var esq = Contorno.Em(q.Xe, zs).Linha(q.Xe, q.Zt).Linha(X0, q.Zt);
            b.ArcoPeloCentro(esq, topo, new Vertice(q.Xe, zs), centro, "Largura / 2");
            b.Extrusao("Arco canto esquerdo", Eixo.Y, yf, q.Yb, esq.Fechar(), Parede());
            var dir = Contorno.Em(X0, q.Zt).Linha(q.Xd, q.Zt).Linha(q.Xd, zs);
            b.ArcoPeloCentro(dir, new Vertice(q.Xd, zs), topo, centro, "Largura / 2");
            b.Extrusao("Arco canto direito", Eixo.Y, yf, q.Yb, dir.Fechar(), Parede());
            b.Caixa("Requadro base", Eixo.Y, (q.Xe, q.Xd), (yf, q.Yb), (Z0, q.Z0i), Req());
        }
        else RequadroReto(b, q, null, yf);
        // prateleiras distribuídas na altura
        for (var i = 1; i <= 3; i++)
        {
            var z = b.Z(Expressoes.Expressao.Canonica($"Altura * {i} / (Prateleiras + 1) - 4mm"));
            b.Caixa($"Prateleira {i}", Eixo.Y, (q.Xei, q.Xdi), (yf, q.Yb), (z, b.Z(z, "8mm")),
                Est(SubcategoriaVetra.Acessorio, "Material_Prateleira", $"Prateleiras > {i - 1}"));
        }
        b.Meta("Vão (sem folha)", 0, "nicho", arco ? "arco" : "retangular", "prateleira");
        b.Cobre(arco ? "Nicho em arco" : "Nicho retangular");
        if (!arco) b.Cobre("5.3 Nichos");
        return Tipos(b);
    }

    private static Receita PassaPrato()
    {
        var b = Base("VAO-CT-PPR", "Vetra Passa-Prato com Bancada (Parede Cortina)",
            "Vão de serviço entre cozinha e sala com bancada de pedra avançando nas duas faces.", 600);
        b.Padrao("Largura", 1200);
        b.Comprimento("Bancada_Avanco", 150, grupo: GrupoParametro.Construcao, min: 0, descricao: "Avanço da bancada em cada face da parede.")
         .Comprimento("Bancada_Espessura", 30, grupo: GrupoParametro.Construcao, min: 10)
         .Material("Material_Bancada", "Granito");
        var q = Planos(b);
        b.Caixa("Bancada", Eixo.Y, (q.Xe, q.Xd), (b.Y(q.Ya, "-Bancada_Avanco"), b.Y(q.Yb, "Bancada_Avanco")), (Z0, b.Z("Bancada_Espessura")),
            Est(SubcategoriaVetra.Peitoril, "Material_Bancada"));
        RequadroReto(b, q, "nunca");
        Guarnicoes(b, q, false);
        b.Meta("Vão (sem folha)", 0, "passa-prato", "cozinha", "bancada", "serviço");
        b.Cobre("Passa-prato (vão de serviço com bancada)");
        return Tipos(b);
    }

    // =================================================================== vãos preenchidos (vazados)

    private static Receita Vazado(string id, string nome, string descricao, string tipo, params string[] cobre)
    {
        var b = Base(id, nome, descricao, 1200);
        b.Padrao("Largura", 1200);
        var q = Planos(b);
        RequadroReto(b, q, null);
        var ri = new RetXZ(q.Xei, q.Xdi, q.Z0i, q.Zti);
        switch (tipo)
        {
            case "cobogo":
                b.Comprimento("Cobogo_Modulo", 200, grupo: GrupoParametro.Construcao, min: 80, descricao: "Tamanho do bloco vazado.")
                 .Comprimento("Cobogo_Parede", 30, grupo: GrupoParametro.Construcao, min: 5, descricao: "Espessura das paredes do bloco.")
                 .Inteiro("Cobogo_Colunas", 4, 0, 20, formula: "roundup((Largura - 2 * Requadro_Espessura) / Cobogo_Modulo) - 1")
                 .Inteiro("Cobogo_Linhas", 5, 0, 20, formula: "roundup((Altura - 2 * Requadro_Espessura) / Cobogo_Modulo) - 1")
                 .Material("Material_Cobogo", "Concreto");
                b.Divisoes("Cobogó", ri, q.Ya, q.Yb, "Cobogo_Parede", "Cobogo_Colunas", "Cobogo_Linhas", 20, "Material_Cobogo", null);
                b.Meta("Vão (sem folha)", 0, "cobogó", "elemento vazado", "ventilação");
                break;
            case "brise":
                b.Comprimento("Brise_Espacamento", 180, grupo: GrupoParametro.Construcao, min: 60)
                 .Comprimento("Brise_Espessura", 40, grupo: GrupoParametro.Construcao, min: 5)
                 .Inteiro("Brises", 5, 0, 30, formula: "roundup((Largura - 2 * Requadro_Espessura) / Brise_Espacamento) - 1")
                 .Material("Material_Brise", "Madeira");
                b.Barras("Brise", ri, q.Ya, q.Yb, "Brises", 30, "Brise_Espessura", "Material_Brise", null);
                b.Meta("Vão (sem folha)", 0, "brise", "aletas verticais", "sombreamento");
                break;
            case "grade":
                b.Comprimento("Grade_Espacamento", 110, grupo: GrupoParametro.Construcao, min: 60, descricao: "Vão livre máximo entre barras.")
                 .Comprimento("Grade_Barra", 16, grupo: GrupoParametro.Construcao, min: 5)
                 .Inteiro("Grade_Barras", 8, 0, 40, formula: "roundup((Largura - 2 * Requadro_Espessura) / (Grade_Espacamento + Grade_Barra)) - 1")
                 .Material("Material_Grade", "Ferro pintado");
                var ym = b.Y("-Grade_Barra / 2");
                var ym1 = b.Y(ym, "Grade_Barra");
                b.Barras("Grade barra", ri, ym, ym1, "Grade_Barras", 40, "Grade_Barra", "Material_Grade", null);
                foreach (var (k, f) in new[] { (1, 1), (2, 4) })
                {
                    var zb = b.Fracao(Eixo.Z, ri.Z0, ri.Z1, f, 5);
                    b.Caixa($"Grade travessa {k}", Eixo.Y, (ri.X0, ri.X1), (b.Y("-25mm"), b.Y("25mm")), (zb, b.Z(zb, "8mm")),
                        Est(SubcategoriaVetra.Acessorio, "Material_Grade"));
                }
                b.Meta("Vão (sem folha)", 0, "grade", "segurança", "barras");
                break;
            case "veneziana":
                b.Comprimento("Lamina_Passo", 80, grupo: GrupoParametro.Construcao, min: 30)
                 .Comprimento("Lamina_Espessura", 15, grupo: GrupoParametro.Construcao, min: 3)
                 .Inteiro("Laminas", 12, 0, 40, formula: "roundup((Altura - 2 * Requadro_Espessura) / Lamina_Passo) - 1")
                 .Material("Material_Laminas", "Alumínio branco");
                b.Laminas("Lâmina", ri, b.Y(q.Ya, "15mm"), b.Y(q.Yb, "-15mm"), "Laminas", 40, "Lamina_Espessura", "Material_Laminas", null, SubcategoriaVetra.Acessorio);
                b.Meta("Vão (sem folha)", 0, "grelha", "veneziana fixa", "ventilação permanente");
                break;
            case "vidro":
                b.Comprimento("Vidro_Espessura", 10, grupo: GrupoParametro.Construcao, min: 4).Material("Material_Vidro", "Vidro");
                b.Caixa("Vidro fixo", Eixo.Y, (ri.X0, ri.X1), (b.Y("-Vidro_Espessura / 2"), b.Y("Vidro_Espessura / 2")), (ri.Z0, ri.Z1),
                    Est(SubcategoriaVetra.Vidro, "Material_Vidro"));
                b.Meta("Vão (sem folha)", 0, "vidro fixo", "sem caixilho", "minimalista", "janela invisível");
                break;
        }
        b.Cobre(cobre);
        return Tipos(b);
    }

    public static IEnumerable<Receita> Todas()
    {
        yield return Retangular("VAO-CT-RET", "Vetra Vão Retangular (Parede Cortina)",
            "Vão retangular com requadro; peitoril, soleira e guarnições opcionais. Serve para passagem, janela ou qualquer recorte.", false, false, false, 1200,
            "5.1 Vãos de passagem e de janela (parede cortina)", "Vão retangular simples");
        yield return Retangular("VAO-CT-PAS", "Vetra Vão de Passagem com Guarnição e Soleira",
            "Passagem sem folha com requadro, soleira de pedra e guarnições nas duas faces.", true, false, true, 2100, "Passagem retangular");
        yield return Retangular("VAO-CT-JAN", "Vetra Vão de Janela com Peitoril e Pingadeira",
            "Vão de janela com requadro e peitoril de pedra com pingadeira; receba a esquadria ou deixe aberto.", false, true, false, 1200,
            "Vão de janela retangular");
        yield return EmArco("VAO-CT-ARC", "Vetra Vão de Passagem em Arco Pleno (Parede Cortina)", "Passagem com arco semicircular e requadro curvo.", Arco.Pleno, true, 2600,
            "Passagem em arco pleno");
        yield return EmArco("VAO-CT-ABA", "Vetra Vão de Passagem em Arco Abatido (Parede Cortina)", "Passagem com arco abatido (flecha paramétrica).", Arco.Abatido, true, 2400,
            "Passagem em arco abatido");
        yield return EmArco("VAO-CT-OGI", "Vetra Vão de Passagem Ogival (Parede Cortina)", "Passagem com arco ogival (gótico).", Arco.Ogival, true, 2900,
            "Passagem ogival");
        yield return EmArco("VAO-CT-JAR", "Vetra Vão de Janela em Arco (Parede Cortina)", "Vão de janela com arco pleno, requadro curvo e peitoril opcional.", Arco.Pleno, false, 1600,
            "Vão de janela em arco");
        yield return Oculo();
        yield return Derrame();
        yield return CantosArredondados();
        yield return Poligonal("VAO-CT-INC", "Vetra Vão com Topo Inclinado", "Recorte com o topo inclinado (trapézio), comum sob escadas e em águas-furtadas.",
            "inclinado", 1600, "Vão com topo inclinado");
        yield return Poligonal("VAO-CT-EMP", "Vetra Vão em Empena (Topo Triangular)", "Recorte pentagonal com topo em empena (triangular).",
            "empena", 1800, "Vão em empena (topo triangular)");
        yield return Poligonal("VAO-CT-LOS", "Vetra Vão em Losango", "Recorte em losango (diamante), decorativo ou de ventilação.",
            "losango", 800, "Vão em losango");
        yield return Nicho(false);
        yield return Nicho(true);
        yield return PassaPrato();
        yield return Vazado("VAO-CT-COB", "Vetra Vão com Cobogó (Parede Cortina)", "Vão preenchido com blocos vazados (cobogó) modulados.", "cobogo",
            "Vão com cobogó (elemento vazado)");
        yield return Vazado("VAO-CT-BRI", "Vetra Vão com Brise Vertical", "Vão com aletas verticais fixas na espessura da parede.", "brise",
            "Vão com brise vertical");
        yield return Vazado("VAO-CT-GRD", "Vetra Vão com Grade Fixa", "Vão com grade de barras verticais e travessas (segurança, ventilação).", "grade",
            "Vão com grade fixa");
        yield return Vazado("VAO-CT-VEN", "Vetra Grelha de Ventilação (Parede Cortina)", "Vão com veneziana fixa de lâminas horizontais (ventilação permanente).", "veneziana",
            "Grelha de ventilação permanente");
        yield return Vazado("VAO-CT-VID", "Vetra Vão com Vidro Fixo sem Caixilho", "Vidro fixo embutido no requadro, sem perfis aparentes (janela invisível).", "vidro",
            "Vão com vidro fixo sem caixilho");
    }
}
