using Vetra.Core.Catalogo;

namespace Vetra.Core.Tests;

public class FormatosVaoTests
{
    public static IEnumerable<object[]> Casos() =>
        from f in Enum.GetValues<FormatoVao>()
        from tam in new[] { (900.0, 2100.0), (1200.0, 1200.0), (2000.0, 900.0), (600.0, 2400.0), (300.0, 300.0) }
        select new object[] { f, tam.Item1, tam.Item2 };

    [Theory]
    [MemberData(nameof(Casos))]
    public void ContornoFechadoDentroDoVaoESemCruzamentos(FormatoVao f, double w, double h)
    {
        var t = FormatosVao.Contorno(f, w, h, new OpcoesFormato());
        Assert.NotEmpty(t);
        for (var i = 0; i < t.Count; i++)
        {
            var fim = t[i].Fim;
            var prox = t[(i + 1) % t.Count].Inicio;
            Assert.True(Math.Abs(fim.U - prox.U) < 1e-6 && Math.Abs(fim.V - prox.V) < 1e-6, $"{f}: trecho {i} não encosta no seguinte");
            Assert.True(Math.Abs(t[i].Inicio.U - t[i].Fim.U) + Math.Abs(t[i].Inicio.V - t[i].Fim.V) > 1, $"{f}: trecho {i} degenerado");
        }
        var pts = FormatosVao.Amostrar(t);
        Assert.All(pts, p => Assert.True(p.U > -0.5 && p.U < w + 0.5 && p.V > -0.5 && p.V < h + 0.5, $"{f}: ponto ({p.U:0.#}, {p.V:0.#}) fora de {w} x {h}"));
        double area = 0;
        for (var i = 0; i < pts.Count; i++)
        {
            var a = pts[i];
            var b = pts[(i + 1) % pts.Count];
            area += a.U * b.V - b.U * a.V;
        }
        // meia-lua e óculo ocupam só parte de vãos muito alongados
        var minimo = f is FormatoVao.MeiaLua or FormatoVao.Oculo ? 0.02 : 0.1;
        Assert.True(area / 2 > minimo * w * h, $"{f}: área {area / 2:0} pequena ou sentido horário");
        // sem autointerseção
        for (var i = 0; i < pts.Count; i++)
        for (var j = i + 2; j < pts.Count; j++)
        {
            if (i == 0 && j == pts.Count - 1) continue;
            Assert.False(Cruzam(pts[i], pts[(i + 1) % pts.Count], pts[j], pts[(j + 1) % pts.Count]), $"{f}: contorno se cruza");
        }
        // arcos com três pontos não colineares
        foreach (var tr in t.Where(x => x.EhArco)) FormatosVao.Circulo(tr.Inicio, tr.Meio!.Value, tr.Fim);
    }

    [Fact]
    public void ArcoPlenoTemTopoNoMeioEOmbreirasRetas()
    {
        var t = FormatosVao.Contorno(FormatoVao.ArcoPleno, 1000, 2400);
        var arco = Assert.Single(t, x => x.EhArco);
        Assert.Equal((500.0, 2400.0), arco.Meio!.Value);
        Assert.Equal(1900, arco.Inicio.V, 6);
        var (_, _, r) = FormatosVao.Circulo(arco.Inicio, arco.Meio.Value, arco.Fim);
        Assert.Equal(500, r, 6);
    }

    private static bool Cruzam((double U, double V) a, (double U, double V) b, (double U, double V) c, (double U, double V) d)
    {
        static double Cr((double U, double V) o, (double U, double V) p, (double U, double V) q) => (p.U - o.U) * (q.V - o.V) - (p.V - o.V) * (q.U - o.U);
        var d1 = Cr(c, d, a);
        var d2 = Cr(c, d, b);
        var d3 = Cr(a, b, c);
        var d4 = Cr(a, b, d);
        const double eps = 1e-6;
        return ((d1 > eps && d2 < -eps) || (d1 < -eps && d2 > eps)) && ((d3 > eps && d4 < -eps) || (d3 < -eps && d4 > eps));
    }
}
