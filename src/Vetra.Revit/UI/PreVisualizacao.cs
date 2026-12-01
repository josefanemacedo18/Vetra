using System;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using Vetra.Core.Visualizacao;

namespace Vetra.Revit.UI;

/// <summary>Converte o desenho do núcleo (elevação + planta) em uma imagem vetorial WPF.</summary>
public static class PreVisualizacao
{
    public static DrawingImage Criar(Desenho d, double largura = 560, double altura = 260)
    {
        var g = new DrawingGroup();
        g.Children.Add(new GeometryDrawing(Brushes.White, null, new RectangleGeometry(new Rect(0, 0, largura, altura))));
        Painel(g, d.Elevacao, 0, 0, largura / 2, altura);
        Painel(g, d.Planta, largura / 2, 0, largura / 2, altura);
        g.Freeze();
        var img = new DrawingImage(g);
        img.Freeze();
        return img;
    }

    private static Brush Pincel(string hex, double opacidade)
    {
        if (hex == "none") return Brushes.Transparent;
        var c = (Color)ColorConverter.ConvertFromString(hex);
        var b = new SolidColorBrush(c) { Opacity = opacidade };
        b.Freeze();
        return b;
    }

    private static void Painel(DrawingGroup g, Vista2D v, double ox, double oy, double w, double h)
    {
        const double margem = 14;
        const double rotulo = 16;
        var (x0, y0, x1, y1) = v.Limites();
        var esc = Math.Min((w - 2 * margem) / Math.Max(1, x1 - x0), (h - 2 * margem - rotulo) / Math.Max(1, y1 - y0));
        var cx = ox + w / 2 - (x0 + x1) / 2 * esc;
        var cy = oy + (h - rotulo) / 2 + (y0 + y1) / 2 * esc;
        Point P((double X, double Y) p) => new(cx + p.X * esc, cy - p.Y * esc);

        var ordem = v.ProfundidadeDecrescente ? v.Poligonos.OrderByDescending(p => p.Profundidade) : v.Poligonos.OrderBy(p => p.Profundidade);
        foreach (var p in ordem)
        {
            var geo = new PathGeometry { FillRule = FillRule.EvenOdd };
            foreach (var anel in p.Aneis.Where(a => a.Count > 1))
            {
                var fig = new PathFigure { StartPoint = P(anel[0]), IsClosed = true, IsFilled = true };
                foreach (var pt in anel.Skip(1)) fig.Segments.Add(new LineSegment(P(pt), true));
                geo.Figures.Add(fig);
            }
            var caneta = new Pen(Pincel(p.Traco, 1), 0.8);
            if (p.Tracejado) caneta.DashStyle = new DashStyle(new double[] { 4, 3 }, 0);
            g.Children.Add(new GeometryDrawing(Pincel(p.Preenchimento, p.Opacidade), caneta, geo));
        }
        foreach (var l in v.Linhas.Where(l => l.Pontos.Count > 1))
        {
            var geo = new PathGeometry();
            var fig = new PathFigure { StartPoint = P(l.Pontos[0]), IsClosed = false, IsFilled = false };
            foreach (var pt in l.Pontos.Skip(1)) fig.Segments.Add(new LineSegment(P(pt), true));
            geo.Figures.Add(fig);
            g.Children.Add(new GeometryDrawing(null, new Pen(Pincel(l.Cor, 1), 0.8) { DashStyle = new DashStyle(new double[] { 5, 3 }, 0) }, geo));
        }
        var texto = new FormattedText(v.Titulo, CultureInfo.CurrentUICulture, FlowDirection.LeftToRight, new Typeface("Segoe UI"), 11, Brushes.SlateGray, 1.0);
        g.Children.Add(new GeometryDrawing(Brushes.SlateGray, null, texto.BuildGeometry(new Point(ox + w / 2 - texto.Width / 2, oy + h - rotulo))));
    }
}
