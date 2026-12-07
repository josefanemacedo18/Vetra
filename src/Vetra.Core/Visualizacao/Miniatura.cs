using System.Globalization;
using System.Text;
using Vetra.Core.Modelo;

namespace Vetra.Core.Visualizacao;

/// <summary>Polígono 2D (com furos) já projetado em uma vista.</summary>
public sealed record Poligono2D(IReadOnlyList<IReadOnlyList<(double X, double Y)>> Aneis, string Preenchimento, string Traco, double Opacidade, bool Tracejado, double Profundidade);

public sealed record Linha2D(IReadOnlyList<(double X, double Y)> Pontos, string Cor);

/// <summary>Uma vista (elevação ou planta) em milímetros, com Y para cima.</summary>
public sealed class Vista2D
{
    public required string Titulo { get; init; }
    /// <summary>Elevação vista do lado interno (−Y): o mais próximo tem menor profundidade e é desenhado por último.</summary>
    public bool ProfundidadeDecrescente { get; init; }
    public List<Poligono2D> Poligonos { get; } = new();
    public List<Linha2D> Linhas { get; } = new();

    public (double MinX, double MinY, double MaxX, double MaxY) Limites()
    {
        var pts = Poligonos.SelectMany(p => p.Aneis.SelectMany(a => a)).Concat(Linhas.SelectMany(l => l.Pontos)).ToList();
        if (pts.Count == 0) return (0, 0, 1, 1);
        return (pts.Min(p => p.X), pts.Min(p => p.Y), pts.Max(p => p.X), pts.Max(p => p.Y));
    }
}

public sealed class Desenho
{
    public required Vista2D Elevacao { get; init; }
    public required Vista2D Planta { get; init; }

    /// <summary>SVG com as duas vistas lado a lado.</summary>
    public string ParaSvg(int largura = 560, int altura = 280, string? titulo = null)
    {
        var sb = new StringBuilder();
        sb.Append(CultureInfo.InvariantCulture, $"<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"{largura}\" height=\"{altura}\" viewBox=\"0 0 {largura} {altura}\">");
        sb.Append("<rect width=\"100%\" height=\"100%\" fill=\"#ffffff\"/>");
        var topo = titulo != null ? 26 : 0;
        if (titulo != null)
            sb.Append(CultureInfo.InvariantCulture, $"<text x=\"10\" y=\"18\" font-family=\"Segoe UI,Arial,sans-serif\" font-size=\"13\" font-weight=\"600\" fill=\"#1f2d3a\">{Escapar(titulo)}</text>");
        var meia = largura / 2.0;
        Painel(sb, Elevacao, 0, topo, meia, altura - topo);
        Painel(sb, Planta, meia, topo, meia, altura - topo);
        sb.Append("</svg>");
        return sb.ToString();
    }

    private static void Painel(StringBuilder sb, Vista2D v, double ox, double oy, double w, double h)
    {
        const double margem = 14;
        const double rotulo = 16;
        sb.Append(CultureInfo.InvariantCulture,
            $"<text x=\"{ox + w / 2:0.#}\" y=\"{oy + h - 4:0.#}\" text-anchor=\"middle\" font-family=\"Segoe UI,Arial,sans-serif\" font-size=\"11\" fill=\"#5b6b7a\">{Escapar(v.Titulo)}</text>");
        var (x0, y0, x1, y1) = v.Limites();
        var esc = Math.Min((w - 2 * margem) / Math.Max(1, x1 - x0), (h - 2 * margem - rotulo) / Math.Max(1, y1 - y0));
        var cx = ox + w / 2 - (x0 + x1) / 2 * esc;
        var cy = oy + (h - rotulo) / 2 + (y0 + y1) / 2 * esc;
        string P((double X, double Y) p) => string.Create(CultureInfo.InvariantCulture, $"{cx + p.X * esc:0.##},{cy - p.Y * esc:0.##}");
        var ordem = v.ProfundidadeDecrescente ? v.Poligonos.OrderByDescending(p => p.Profundidade) : v.Poligonos.OrderBy(p => p.Profundidade);
        foreach (var p in ordem)
        {
            var d = string.Join(" ", p.Aneis.Where(a => a.Count > 1).Select(a => "M" + string.Join(" L", a.Select(P)) + " Z"));
            var tr = p.Tracejado ? " stroke-dasharray=\"4 3\"" : "";
            sb.Append(CultureInfo.InvariantCulture,
                $"<path d=\"{d}\" fill=\"{p.Preenchimento}\" fill-opacity=\"{p.Opacidade:0.##}\" fill-rule=\"evenodd\" stroke=\"{p.Traco}\" stroke-width=\"0.8\"{tr}/>");
        }
        foreach (var l in v.Linhas)
            sb.Append(CultureInfo.InvariantCulture, $"<polyline points=\"{string.Join(" ", l.Pontos.Select(P))}\" fill=\"none\" stroke=\"{l.Cor}\" stroke-width=\"0.8\" stroke-dasharray=\"5 3\"/>");
    }

    private static string Escapar(string s) => s.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;");
}

/// <summary>
/// Gera a pré-visualização (elevação frontal e planta) de uma receita para um tipo, projetando cada forma visível.
/// Não depende do Revit.
/// </summary>
public static class Miniatura
{
    /// <summary>Altura do plano de corte da planta (mm, coordenadas da receita); nulo = vista de topo.</summary>
    public static double? AlturaDeCorte(Receita r, AvaliacaoReceita a)
    {
        double N(string p) => r.Parametro(p) != null ? a.Numero(p) : 0;
        return r.Modelo switch
        {
            ModeloFamilia.Porta or ModeloFamilia.PortaCortina => Math.Min(1200, N("Altura") / 2 + 150),
            ModeloFamilia.Janela or ModeloFamilia.PainelCortina => N("Altura") / 2,
            ModeloFamilia.BaseadaEmParede => r.Parametro("Altura_Centro") != null ? N("Altura_Centro") : N("Altura_Base") + N("Altura") / 2,
            _ => null,
        };
    }

    public static Desenho Gerar(Receita r, TipoFamilia? tipo = null)
    {
        var a = AvaliacaoReceita.Avaliar(r, tipo ?? r.Tipos.FirstOrDefault());
        var face = r.Modelo == ModeloFamilia.BaseadaEmFace;
        // claraboias com perfis extrudados ao longo de X (shed) ficam mais legíveis vistas pelo lado
        var lateralY = face && r.Formas.OfType<Extrusao>().Any(e => e.Eixo == Eixo.X && e.Externo.Segmentos.Count == 3);
        var elev = new Vista2D { Titulo = face && r.Categoria != CategoriaVetra.GuardaCorpo && r.Categoria != CategoriaVetra.Porta ? "Vista lateral" : "Elevação", ProfundidadeDecrescente = true };
        var planta = new Vista2D { Titulo = face ? "Planta" : "Planta (corte)" };
        var corte = AlturaDeCorte(r, a);
        foreach (var f in r.Formas)
        {
            try
            {
                if (!f.Estilo.Vazio && !a.Condicao(f.Estilo.Visivel)) continue;
                var (cor, opac) = Cor(r, f.Estilo);
                var traco = f.Estilo.Vazio ? "#c0392b" : "#2b3a48";
                var hElev = lateralY ? Eixo.Y : Eixo.X;
                var pElev = lateralY ? Eixo.X : Eixo.Y;
                foreach (var (aneis, prof) in Projetar(f, a, hElev, Eixo.Z, pElev))
                    elev.Poligonos.Add(new Poligono2D(aneis, f.Estilo.Vazio ? "none" : cor, traco, f.Estilo.Vazio ? 0 : opac, f.Estilo.Vazio, prof));
                if (f.Estilo.OcultarEmPlanta) continue;
                var emCorte = corte.HasValue ? Cortar(f, a, corte.Value) : null;
                if (emCorte is { } cortadas)
                {
                    foreach (var aneis in cortadas)
                        planta.Poligonos.Add(new Poligono2D(aneis, f.Estilo.Vazio ? "none" : Escurecer(cor), traco, f.Estilo.Vazio ? 0 : Math.Max(opac, 0.85), f.Estilo.Vazio, 1e9));
                    continue;
                }
                if (corte.HasValue && Faixa(f, a).Min > corte.Value) continue; // acima do corte: não aparece
                foreach (var (aneis, prof) in Projetar(f, a, Eixo.X, Eixo.Y, Eixo.Z))
                    planta.Poligonos.Add(new Poligono2D(aneis, f.Estilo.Vazio ? "none" : cor, traco, f.Estilo.Vazio ? 0 : opac, f.Estilo.Vazio, prof));
            }
            catch
            {
                // forma inválida para este tipo: o validador informa
            }
        }
        // contorno da abertura retangular do template (portas, janelas e vãos sem forma especial)
        // vãos de parede cortina: o recorte é o próprio painel
        var recorteCortina = r.Categoria == CategoriaVetra.Vao && r.Modelo == ModeloFamilia.PainelCortina;
        if ((r.Modelo is ModeloFamilia.Porta or ModeloFamilia.Janela && !r.SubstituirAberturaDoModelo || recorteCortina) && r.Parametro("Largura") != null)
        {
            var w = a.Numero("Largura") / 2;
            var h = a.Numero("Altura");
            elev.Poligonos.Add(new Poligono2D(new[] { Ret(-w, w, 0, h) }, "none", "#c0392b", 0, true, -1e9));
            if (recorteCortina && r.Parametro("Parede_Espessura") != null)
            {
                // planta: a parede dos dois lados do recorte
                var e = a.Numero("Parede_Espessura") / 2;
                foreach (var (x0, x1) in new[] { (-w - 300, -w), (w, w + 300) })
                    planta.Poligonos.Add(new Poligono2D(new[] { Ret(x0, x1, -e, e) }, "#d8d2c4", "#2b3a48", 0.9, false, 1e9));
            }
        }
        foreach (var s in r.Simbolos)
        {
            try
            {
                if (!a.Condicao(s.Visivel)) continue;
                var pts = Geometria2D.Amostrar(s.Linhas, a).Select(p => (p.U, p.V)).ToList();
                (s.Vista == VistaSimbolo.Planta ? planta : elev).Linhas.Add(new Linha2D(pts, "#c0392b"));
            }
            catch
            {
                // símbolo inválido para este tipo
            }
        }
        return new Desenho { Elevacao = elev, Planta = planta };
    }

    public static string Svg(Receita r, int largura = 560, int altura = 280, bool comTitulo = true) =>
        Gerar(r).ParaSvg(largura, altura, comTitulo ? $"{r.Nome}  ·  {r.Id}" : null);

    private static (string Cor, double Opacidade) Cor(Receita r, EstiloForma e)
    {
        var mat = e.Material != null ? r.Parametro(e.Material)?.PadraoTexto ?? "" : "";
        var m = mat.ToLowerInvariant();
        if (e.Sub == SubcategoriaVetra.Vidro || m.Contains("vidro") || m.Contains("acr") || m.Contains("policarbonato")) return ("#9fcbe8", 0.55);
        if (m.Contains("madeira") || m.Contains("carvalho")) return ("#c49a6c", 0.95);
        if (m.Contains("concreto")) return ("#b9b4ad", 0.6);
        if (m.Contains("granito") || m.Contains("porcelanato")) return ("#a59f98", 0.9);
        if (m.Contains("tela")) return ("#5d6670", 0.3);
        if (m.Contains("pvc") || m.Contains("branco") || m.Contains("gesso")) return ("#eef1f4", 0.95);
        return e.Sub switch
        {
            SubcategoriaVetra.Ferragem => ("#3b4652", 1),
            SubcategoriaVetra.Guarnicao => ("#d8c4a6", 0.9),
            SubcategoriaVetra.Peitoril => ("#b0a99f", 0.9),
            SubcategoriaVetra.Folha or SubcategoriaVetra.Painel => ("#c9d2db", 0.95),
            _ => ("#8c99a6", 0.95),
        };
    }

    private static double Pos(AvaliacaoReceita a, string plano) => a.Posicao(plano);

    private static string Escurecer(string hex)
    {
        if (hex.Length != 7) return hex;
        int C(int i) => (int)(Convert.ToInt32(hex.Substring(i, 2), 16) * 0.72);
        return $"#{C(1):x2}{C(3):x2}{C(5):x2}";
    }

    /// <summary>Faixa vertical (Z) ocupada pela forma.</summary>
    private static (double Min, double Max) Faixa(Forma f, AvaliacaoReceita a)
    {
        switch (f)
        {
            case Extrusao e when e.Eixo == Eixo.Z:
                return (Math.Min(Pos(a, e.Inicio), Pos(a, e.Fim)), Math.Max(Pos(a, e.Inicio), Pos(a, e.Fim)));
            case Extrusao e:
            {
                var pts = Geometria2D.Amostrar(e.Externo, a);
                return (pts.Min(p => p.V), pts.Max(p => p.V));
            }
            case Revolucao rv:
            {
                var pts = Geometria2D.Amostrar(rv.Perfil, a);
                return (pts.Min(p => p.V), pts.Max(p => p.V));
            }
            case Mistura m:
                return (Math.Min(Pos(a, m.Base), Pos(a, m.Topo)), Math.Max(Pos(a, m.Base), Pos(a, m.Topo)));
            default:
                return (0, 0);
        }
    }

    /// <summary>Seção horizontal da forma na altura <paramref name="z"/>; nulo quando a forma não é cortada.</summary>
    private static List<IReadOnlyList<IReadOnlyList<(double X, double Y)>>>? Cortar(Forma f, AvaliacaoReceita a, double z)
    {
        var (z0, z1) = Faixa(f, a);
        if (z < z0 || z > z1) return null;
        switch (f)
        {
            case Extrusao e when e.Eixo == Eixo.Z:
            {
                var aneis = new List<IReadOnlyList<(double, double)>> { Geometria2D.Amostrar(e.Externo, a).Select(p => (p.U, p.V)).ToList() };
                aneis.AddRange(e.Furos.Select(c => (IReadOnlyList<(double, double)>)Geometria2D.Amostrar(c, a).Select(p => (p.U, p.V)).ToList()));
                return new() { aneis };
            }
            case Extrusao e:
            {
                // perfil vertical (XZ ou YZ): intervalos onde a linha z corta o perfil (regra par/ímpar)
                var cortes = new List<double>();
                foreach (var c in new[] { e.Externo }.Concat(e.Furos))
                {
                    var pts = Geometria2D.Amostrar(c, a);
                    for (var i = 0; i < pts.Count; i++)
                    {
                        var p = pts[i];
                        var q = pts[(i + 1) % pts.Count];
                        if ((p.V <= z && q.V > z) || (q.V <= z && p.V > z))
                            cortes.Add(p.U + (z - p.V) / (q.V - p.V) * (q.U - p.U));
                    }
                }
                cortes.Sort();
                var w0 = Pos(a, e.Inicio);
                var w1 = Pos(a, e.Fim);
                var r = new List<IReadOnlyList<IReadOnlyList<(double, double)>>>();
                for (var i = 0; i + 1 < cortes.Count; i += 2)
                {
                    var ret = e.Eixo == Eixo.Y
                        ? Ret(cortes[i], cortes[i + 1], Math.Min(w0, w1), Math.Max(w0, w1))
                        : Ret(Math.Min(w0, w1), Math.Max(w0, w1), cortes[i], cortes[i + 1]);
                    r.Add(new[] { ret });
                }
                return r;
            }
            case Revolucao rv:
            {
                var ax = Pos(a, rv.EixoX);
                var ay = Pos(a, rv.EixoY);
                var pts = Geometria2D.Amostrar(rv.Perfil, a);
                var raio = 0.0;
                for (var i = 0; i < pts.Count; i++)
                {
                    var p = pts[i];
                    var q = pts[(i + 1) % pts.Count];
                    if ((p.V <= z && q.V > z) || (q.V <= z && p.V > z))
                        raio = Math.Max(raio, Math.Abs(p.U + (z - p.V) / (q.V - p.V) * (q.U - p.U) - ax));
                }
                var circ = Enumerable.Range(0, 48).Select(i => (ax + raio * Math.Cos(i * Math.PI / 24), ay + raio * Math.Sin(i * Math.PI / 24))).ToList();
                return new() { new[] { (IReadOnlyList<(double, double)>)circ } };
            }
            default:
                return null;
        }
    }

    private static IReadOnlyList<(double, double)> Ret(double x0, double x1, double y0, double y1) =>
        new[] { (x0, y0), (x1, y0), (x1, y1), (x0, y1) };

    private static IEnumerable<(IReadOnlyList<IReadOnlyList<(double X, double Y)>> Aneis, double Prof)> Projetar(Forma f, AvaliacaoReceita a, Eixo h, Eixo v, Eixo p)
    {
        switch (f)
        {
            case Extrusao e:
            {
                var (eu, ev) = Receita.EixosDoPerfil(e.Eixo);
                var w0 = Pos(a, e.Inicio);
                var w1 = Pos(a, e.Fim);
                var ext = Geometria2D.Amostrar(e.Externo, a);
                if (e.Eixo == p)
                {
                    // perfil visto de frente (com furos); profundidade = face mais próxima
                    var aneis = new List<IReadOnlyList<(double, double)>> { Orientar(ext, eu, ev, h) };
                    aneis.AddRange(e.Furos.Select(c => Orientar(Geometria2D.Amostrar(c, a), eu, ev, h)));
                    yield return (aneis, Math.Max(w0, w1));
                }
                else
                {
                    // extrusão vista de lado: retângulo entre os planos × extensão do perfil
                    var outroEixo = eu == p ? ev : eu;
                    var vals = ext.Select(pt => outroEixo == eu ? pt.U : pt.V).ToList();
                    var prof = ext.Select(pt => p == eu ? pt.U : pt.V).Max();
                    var (a0, a1) = (Math.Min(w0, w1), Math.Max(w0, w1));
                    var (b0, b1) = (vals.Min(), vals.Max());
                    yield return (new[] { e.Eixo == h ? Ret(a0, a1, b0, b1) : Ret(b0, b1, a0, a1) }, prof);
                }
                break;
            }
            case Revolucao rv:
            {
                var ax = Pos(a, rv.EixoX);
                var ay = Pos(a, rv.EixoY);
                var pts = Geometria2D.Amostrar(rv.Perfil, a);
                var rmax = pts.Max(pt => Math.Abs(pt.U - ax));
                if (p == Eixo.Z)
                {
                    var c = Enumerable.Range(0, 48).Select(i => (ax + rmax * Math.Cos(i * Math.PI / 24), ay + rmax * Math.Sin(i * Math.PI / 24))).ToList();
                    yield return (new[] { c }, pts.Max(pt => pt.V));
                }
                else
                {
                    var dir = pts.Select(pt => (ax + Math.Abs(pt.U - ax), pt.V)).ToList();
                    var esq = pts.Select(pt => (ax - Math.Abs(pt.U - ax), pt.V)).Reverse().ToList();
                    yield return (new[] { (IReadOnlyList<(double, double)>)dir.Concat(esq).ToList() }, ay + rmax);
                }
                break;
            }
            case Mistura m:
            {
                var zb = Pos(a, m.Base);
                var zt = Pos(a, m.Topo);
                var pb = Geometria2D.Amostrar(m.PerfilBase, a);
                var pt2 = Geometria2D.Amostrar(m.PerfilTopo, a);
                if (p == Eixo.Z)
                {
                    yield return (new[] { (IReadOnlyList<(double, double)>)pb.Select(q => (q.U, q.V)).ToList() }, zb);
                    yield return (new[] { (IReadOnlyList<(double, double)>)pt2.Select(q => (q.U, q.V)).ToList() }, zt);
                }
                else
                {
                    double Min(List<Geometria2D.P> l) => h == Eixo.X ? l.Min(q => q.U) : l.Min(q => q.V);
                    double Max(List<Geometria2D.P> l) => h == Eixo.X ? l.Max(q => q.U) : l.Max(q => q.V);
                    yield return (new[] { (IReadOnlyList<(double, double)>)new[] { (Min(pb), zb), (Max(pb), zb), (Max(pt2), zt), (Min(pt2), zt) } },
                        pb.Max(q => h == Eixo.X ? q.V : q.U));
                }
                break;
            }
        }
    }

    /// <summary>Converte pontos (u, v) do perfil para (horizontal, vertical) da vista.</summary>
    private static IReadOnlyList<(double, double)> Orientar(List<Geometria2D.P> pts, Eixo eu, Eixo ev, Eixo h) =>
        eu == h ? pts.Select(q => (q.U, q.V)).ToList() : pts.Select(q => (q.V, q.U)).ToList();
}
