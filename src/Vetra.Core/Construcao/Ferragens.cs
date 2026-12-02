using System.Globalization;
using Vetra.Core.Modelo;
using static Vetra.Core.Construcao.Pecas;

namespace Vetra.Core.Construcao;

/// <summary>Modelos de maçaneta/puxador de porta (parâmetro Modelo_Macaneta).</summary>
public enum ModeloMacaneta
{
    /// <summary>Alavanca tubular reta com roseta redonda e espelho de cilindro.</summary>
    AlavancaReta = 1,
    /// <summary>Alavanca com ponta curvada para a porta (não prende roupa), roseta e espelho.</summary>
    AlavancaCurva = 2,
    /// <summary>Puxador tubular vertical com dois pés (portas de vidro, pivotantes, alumínio).</summary>
    PuxadorTubular = 3,
    /// <summary>Puxador barra chata vertical com pés redondos.</summary>
    PuxadorBarra = 4,
    /// <summary>Puxador concha embutido (portas de correr).</summary>
    Concha = 5,
}

/// <summary>
/// Ferragens detalhadas montadas com perfis circulares e arredondados (cilindros, discos, perfis "estádio"),
/// com medidas reais de catálogo. Todas as peças só aparecem no nível de detalhe alto e ficam fora da planta.
/// </summary>
public static class Ferragens
{
    public const string ParametroModelo = "Modelo_Macaneta";

    public static string Mm(double v) => (v < 0 ? "-" : "") + Math.Abs(v).ToString("0.##", CultureInfo.InvariantCulture) + "mm";

    private static string Mm2(double v)
    {
        // valores com meio milímetro viram fração inteira (o Revit não aceita decimais em todas as línguas)
        var dobro = Math.Round(v * 2);
        return Math.Abs(dobro % 2) < 1e-9 ? Mm(dobro / 2) : $"{Mm(dobro)} / 2";
    }

    /// <summary>Contorno circular (dois semicírculos) centrado em (<paramref name="cu"/>, <paramref name="cv"/>).</summary>
    public static Contorno Circulo(ReceitaBuilder b, Eixo eu, string cu, string cv, double raio)
    {
        var r = Mm2(raio);
        var u0 = b.Plano(eu, cu, Mm2(-raio));
        var u1 = b.Plano(eu, cu, r);
        return Contorno.Em(u0, cv).Arco(u1, cv, r, LadoArco.Esquerda).Arco(u0, cv, r, LadoArco.Esquerda);
    }

    /// <summary>
    /// Perfil "estádio" (retângulo com pontas semicirculares) para uma extrusão ao longo de <paramref name="extrusao"/>,
    /// alongado no eixo <paramref name="longo"/> (um dos dois eixos do perfil).
    /// </summary>
    public static Contorno Estadio(ReceitaBuilder b, Eixo extrusao, Eixo longo, string cLongo, string cCurto, double comprimento, double largura)
    {
        var (pu, pv) = Receita.EixosDoPerfil(extrusao);
        if (longo != pu && longo != pv) throw new ArgumentException($"Eixo {longo} não pertence ao perfil da extrusão em {extrusao}.");
        var curto = longo == pu ? pv : pu;
        var r = largura / 2;
        var meio = comprimento / 2 - r;
        if (meio <= 0.5) return longo == pu ? Circulo(b, pu, cLongo, cCurto, r) : Circulo(b, pu, cCurto, cLongo, r);
        var l0 = b.Plano(longo, cLongo, Mm2(-meio));
        var l1 = b.Plano(longo, cLongo, Mm2(meio));
        var s0 = b.Plano(curto, cCurto, Mm2(-r));
        var s1 = b.Plano(curto, cCurto, Mm2(r));
        // caminho em (longo, curto): anti-horário com arcos para fora; trocar os eixos espelha o sentido do bojo
        var lado = longo == pu ? LadoArco.Direita : LadoArco.Esquerda;
        (string U, string V) P(string l, string c) => longo == pu ? (l, c) : (c, l);
        var a = P(l0, s0);
        var c1 = Contorno.Em(a.U, a.V);
        var q = P(l1, s0);
        c1.Linha(q.U, q.V);
        q = P(l1, s1);
        c1.Arco(q.U, q.V, Mm2(r), lado);
        q = P(l0, s1);
        c1.Linha(q.U, q.V);
        return c1.Arco(a.U, a.V, Mm2(r), lado);
    }

    private static string Plano(ReceitaBuilder b, Eixo e, string base_, double mm) => mm == 0 ? base_ : b.Plano(e, base_, Mm2(mm));

    /// <summary>Cilindro ao longo de <paramref name="eixo"/>, com centro (cu, cv) no plano do perfil.</summary>
    public static void Cilindro(ReceitaBuilder b, string nome, Eixo eixo, string cu, string cv, double raio, string ini, string fim, EstiloForma est)
    {
        var (eu, _) = Receita.EixosDoPerfil(eixo);
        b.Extrusao(nome, eixo, ini, fim, Circulo(b, eu, cu, cv, raio), est);
    }

    /// <summary>Acrescenta à receita o parâmetro de escolha do modelo de maçaneta (se ainda não existir).</summary>
    public static void GarantirParametros(ReceitaBuilder b)
    {
        if (!b.Tem(ParametroModelo))
            b.Inteiro(ParametroModelo, (int)ModeloMacaneta.AlavancaReta, 1, 5,
                "Maçaneta/puxador: 1 alavanca reta, 2 alavanca curva, 3 puxador tubular, 4 puxador barra, 5 concha embutida.");
        if (!b.Tem("Macaneta_Altura")) b.Comprimento("Macaneta_Altura", 1000, grupo: GrupoParametro.Construcao, descricao: "Altura do eixo da maçaneta.");
    }

    /// <summary>Modelo de maçaneta mais adequado ao tipo de abertura.</summary>
    public static ModeloMacaneta ModeloPadrao(string movimento, string id) => movimento switch
    {
        "Correr" => ModeloMacaneta.Concha,
        "Pivotante" or "Giratória" => ModeloMacaneta.PuxadorTubular,
        _ when id.Contains("VID") || id.Contains("INX") => ModeloMacaneta.PuxadorTubular,
        _ => ModeloMacaneta.AlavancaReta,
    };

    private static EstiloForma Ferro(string? vis, bool ocultarPlanta) => Est(SubcategoriaVetra.Ferragem, "Material_Ferragem", vis, ocultarPlanta, true);

    // =================================================================== portas

    /// <summary>
    /// Maçaneta/puxador de uma face da folha. <paramref name="xEixo"/> é o eixo da maçaneta (no lado da fechadura),
    /// <paramref name="paraDentro"/> (+1/−1) é o sentido em X que aponta para o centro da folha,
    /// <paramref name="yFace"/> é a face da folha e <paramref name="ladoY"/> (+1/−1) o lado para onde a peça se projeta.
    /// Cada modelo só aparece quando Modelo_Macaneta tem o seu número.
    /// </summary>
    public static void Macaneta(ReceitaBuilder b, string nome, string xEixo, int paraDentro, string zEixo, string yFace, int ladoY,
        string? vis, bool ocultarPlanta)
    {
        string Y(double mm) => Plano(b, Eixo.Y, yFace, ladoY * mm);
        string X(double mm) => Plano(b, Eixo.X, xEixo, paraDentro * mm);
        string Z(double mm) => Plano(b, Eixo.Z, zEixo, mm);
        string? M(params ModeloMacaneta[] ms) => Expressoes.Expressao.E(vis, ms.Length == 1
            ? $"{ParametroModelo} = {(int)ms[0]}"
            : "or(" + string.Join(", ", ms.Select(m => $"{ParametroModelo} = {(int)m}")) + ")");
        (string, string) Faixa(double a, double c) => ladoY > 0 ? (Y(a), Y(c)) : (Y(c), Y(a));

        // ---- alavancas (1, 2): roseta escalonada, haste, alavanca tubular, espelho de cilindro
        var alav = M(ModeloMacaneta.AlavancaReta, ModeloMacaneta.AlavancaCurva);
        var (r0, r1) = Faixa(0, 7);
        b.Extrusao($"{nome} roseta", Eixo.Y, r0, r1, Circulo(b, Eixo.X, xEixo, zEixo, 26), Ferro(alav, ocultarPlanta));
        var (r2, r3) = Faixa(7, 10);
        b.Extrusao($"{nome} roseta borda", Eixo.Y, r2, r3, Circulo(b, Eixo.X, xEixo, zEixo, 21), Ferro(alav, ocultarPlanta));
        var (h0, h1) = Faixa(10, 58);
        b.Extrusao($"{nome} haste", Eixo.Y, h0, h1, Circulo(b, Eixo.X, xEixo, zEixo, 9), Ferro(alav, ocultarPlanta));
        // alavanca: tubo Ø19 ao longo de X, centrado a 48 mm da face
        var yc = Y(48);
        var (xa0, xa1) = paraDentro > 0 ? (X(-9), X(128)) : (X(128), X(-9));
        b.Extrusao($"{nome} alavanca", Eixo.X, xa0, xa1, Circulo(b, Eixo.Y, yc, zEixo, 19.0 / 2), Ferro(alav, ocultarPlanta));
        // ponta: na alavanca reta um tampão; na curva, retorno de 26 mm em direção à porta
        var (p0, p1) = paraDentro > 0 ? (X(128), X(134)) : (X(134), X(128));
        b.Extrusao($"{nome} ponteira", Eixo.X, p0, p1, Circulo(b, Eixo.Y, yc, zEixo, 8), Ferro(M(ModeloMacaneta.AlavancaReta), ocultarPlanta));
        var xr = X(119);
        var (c0, c1) = Faixa(22, 48);
        b.Extrusao($"{nome} retorno", Eixo.Y, c0, c1, Circulo(b, Eixo.X, xr, zEixo, 19.0 / 2), Ferro(M(ModeloMacaneta.AlavancaCurva), ocultarPlanta));
        // espelho redondo do cilindro, 85 mm abaixo do eixo da maçaneta
        var zc = Z(-85);
        var (e0, e1) = Faixa(0, 8);
        b.Extrusao($"{nome} espelho", Eixo.Y, e0, e1, Circulo(b, Eixo.X, xEixo, zc, 20), Ferro(alav, ocultarPlanta));
        var (k0, k1) = Faixa(8, 11);
        b.Extrusao($"{nome} cilindro", Eixo.Y, k0, k1, Circulo(b, Eixo.X, xEixo, zc, 8.5), Ferro(alav, ocultarPlanta));

        // ---- puxador tubular (3): tubo Ø32 x 600 a 65 mm da face, dois pés Ø20
        var tub = M(ModeloMacaneta.PuxadorTubular);
        var xt = X(25);
        var yt = Y(65);
        b.Extrusao($"{nome} puxador tubular", Eixo.Z, Z(-300), Z(300), Circulo(b, Eixo.X, xt, yt, 16), Ferro(tub, ocultarPlanta));
        var (t0, t1) = Faixa(0, 65);
        foreach (var (k, dz) in new[] { (1, -240.0), (2, 240.0) })
            b.Extrusao($"{nome} puxador tubular pé {k}", Eixo.Y, t0, t1, Circulo(b, Eixo.X, xt, Z(dz), 10), Ferro(tub, ocultarPlanta));

        // ---- puxador barra (4): barra 30 x 12 com cantos arredondados, 500 mm, pés Ø16
        var bar = M(ModeloMacaneta.PuxadorBarra);
        var yb = Y(56);
        b.Extrusao($"{nome} puxador barra", Eixo.Z, Z(-250), Z(250), Estadio(b, Eixo.Z, Eixo.X, xt, yb, 30, 12), Ferro(bar, ocultarPlanta));
        var (bp0, bp1) = Faixa(0, 50);
        foreach (var (k, dz) in new[] { (1, -200.0), (2, 200.0) })
            b.Extrusao($"{nome} puxador barra pé {k}", Eixo.Y, bp0, bp1, Circulo(b, Eixo.X, xt, Z(dz), 8), Ferro(bar, ocultarPlanta));

        // ---- concha embutida (5): aro "estádio" 45 x 160 com o rebaixo marcado
        var con = M(ModeloMacaneta.Concha);
        var (q0, q1) = Faixa(-1, 2);
        var xq = X(-15);
        b.Extrusao($"{nome} concha", Eixo.Y, q0, q1, Estadio(b, Eixo.Y, Eixo.Z, zEixo, xq, 160, 45), Ferro(con, ocultarPlanta),
            Estadio(b, Eixo.Y, Eixo.Z, zEixo, xq, 130, 27));
    }

    /// <summary>
    /// Dobradiça de pino aparente: cilindro Ø14 x 100 com o eixo em (<paramref name="xEixo"/>, <paramref name="yEixo"/>)
    /// e ponteiras Ø10 em cima e embaixo.
    /// </summary>
    public static void Dobradica(ReceitaBuilder b, string nome, string xEixo, string yEixo, string zCentro, string? vis, bool ocultarPlanta)
    {
        string Z(double mm) => Plano(b, Eixo.Z, zCentro, mm);
        var est = Ferro(vis, ocultarPlanta);
        b.Extrusao(nome, Eixo.Z, Z(-50), Z(50), Circulo(b, Eixo.X, xEixo, yEixo, 7), est);
        b.Extrusao(nome + " ponteira inferior", Eixo.Z, Z(-58), Z(-50), Circulo(b, Eixo.X, xEixo, yEixo, 5), est);
        b.Extrusao(nome + " ponteira superior", Eixo.Z, Z(50), Z(58), Circulo(b, Eixo.X, xEixo, yEixo, 5), est);
    }

    /// <summary>Barra antipânico: caixas de comando arredondadas nas pontas e barra de empurrar Ø30.</summary>
    public static void BarraAntipanico(ReceitaBuilder b, string nome, string xA, string xB, string zEixo, string yFace, int ladoY, string? vis, bool ocultarPlanta)
    {
        string Y(double mm) => Plano(b, Eixo.Y, yFace, ladoY * mm);
        (string, string) Faixa(double a, double c) => ladoY > 0 ? (Y(a), Y(c)) : (Y(c), Y(a));
        var est = Ferro(vis, ocultarPlanta);
        var yc = Y(55);
        var (y0, y1) = Faixa(0, 80);
        var xa1 = b.X(xA, "60mm");
        var xb0 = b.X(xB, "-60mm");
        b.Extrusao(nome + " caixa 1", Eixo.X, xA, xa1, Estadio(b, Eixo.X, Eixo.Z, zEixo, Meio(b, y0, y1), 90, 80), est);
        b.Extrusao(nome + " caixa 2", Eixo.X, xb0, xB, Estadio(b, Eixo.X, Eixo.Z, zEixo, Meio(b, y0, y1), 90, 80), est);
        b.Extrusao(nome + " barra", Eixo.X, xa1, xb0, Circulo(b, Eixo.Y, yc, zEixo, 15), est);
    }

    private static string Meio(ReceitaBuilder b, string a, string c) => b.Meio(Eixo.Y, a, c);

    /// <summary>Mola aérea: corpo arredondado 280 x 55 x 60 junto ao topo da folha e braço articulado.</summary>
    public static void MolaAerea(ReceitaBuilder b, string nome, string xDobradica, int paraDentro, string zTopo, string yFace, int ladoY, string? vis, bool ocultarPlanta)
    {
        string Y(double mm) => Plano(b, Eixo.Y, yFace, ladoY * mm);
        string X(double mm) => Plano(b, Eixo.X, xDobradica, paraDentro * mm);
        var est = Ferro(vis, ocultarPlanta);
        var zc = b.Z(zTopo, "-40mm");
        var (x0, x1) = paraDentro > 0 ? (X(60), X(340)) : (X(340), X(60));
        b.Extrusao(nome + " corpo", Eixo.X, x0, x1, Estadio(b, Eixo.X, Eixo.Z, zc, Y(30), 60, 55), est);
        var (bx0, bx1) = paraDentro > 0 ? (X(20), X(320)) : (X(320), X(20));
        var (by0, by1) = ladoY > 0 ? (Y(60), Y(72)) : (Y(72), Y(60));
        b.Caixa(nome + " braço", Eixo.X, (bx0, bx1), (by0, by1), (b.Z(zTopo, "-14mm"), b.Z(zTopo, "6mm")), est);
    }

    // =================================================================== janelas

    /// <summary>
    /// Manopla de janela (cremona): base arredondada 30 x 80 na face e alavanca Ø12 de 95 mm apontando para baixo
    /// (<paramref name="horizontal"/> = alavanca deitada, para basculantes e maxim-ar).
    /// </summary>
    public static void Manopla(ReceitaBuilder b, string nome, string xEixo, string zEixo, string yFace, int ladoY, bool horizontal, string? vis)
    {
        string Y(double mm) => Plano(b, Eixo.Y, yFace, ladoY * mm);
        (string, string) Faixa(double a, double c) => ladoY > 0 ? (Y(a), Y(c)) : (Y(c), Y(a));
        var est = Ferro(vis, false);
        var (y0, y1) = Faixa(0, 10);
        var basePerfil = horizontal ? Estadio(b, Eixo.Y, Eixo.X, xEixo, zEixo, 80, 30) : Estadio(b, Eixo.Y, Eixo.Z, zEixo, xEixo, 80, 30);
        b.Extrusao(nome + " base", Eixo.Y, y0, y1, basePerfil, est);
        var (h0, h1) = Faixa(10, 30);
        b.Extrusao(nome + " haste", Eixo.Y, h0, h1, Circulo(b, Eixo.X, xEixo, zEixo, 8), est);
        var yc = Y(26);
        if (horizontal)
            b.Extrusao(nome + " alavanca", Eixo.X, b.X(xEixo, "-6mm"), b.X(xEixo, "95mm"), Circulo(b, Eixo.Y, yc, zEixo, 6), est);
        else
            b.Extrusao(nome + " alavanca", Eixo.Z, b.Z(zEixo, "-95mm"), b.Z(zEixo, "6mm"), Circulo(b, Eixo.X, xEixo, yc, 6), est);
    }

    /// <summary>Fecho concha de janela de correr: espelho arredondado 25 x 90 com alavanca curta.</summary>
    public static void FechoConcha(ReceitaBuilder b, string nome, string xEixo, string zEixo, string yFace, int ladoY, string? vis)
    {
        string Y(double mm) => Plano(b, Eixo.Y, yFace, ladoY * mm);
        (string, string) Faixa(double a, double c) => ladoY > 0 ? (Y(a), Y(c)) : (Y(c), Y(a));
        var est = Ferro(vis, false);
        var (y0, y1) = Faixa(0, 6);
        b.Extrusao(nome + " espelho", Eixo.Y, y0, y1, Estadio(b, Eixo.Y, Eixo.Z, zEixo, xEixo, 90, 25), est);
        var (l0, l1) = Faixa(6, 20);
        b.Extrusao(nome + " alavanca", Eixo.Y, l0, l1, Estadio(b, Eixo.Y, Eixo.Z, b.Z(zEixo, "12mm"), xEixo, 40, 12), est);
    }
}
