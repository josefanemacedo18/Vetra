using System;
using System.Collections.Generic;
using System.Linq;
using Autodesk.Revit.DB;
using Vetra.Core.Catalogo;
using static Vetra.Revit.Motor.Unidades;

namespace Vetra.Revit.Motor;

/// <summary>
/// Dá formato ao recorte: substitui o perfil de elevação da parede cortina embutida (retângulo) pelo contorno do formato
/// (arco, óculo, empena...). O Revit ajusta automaticamente o recorte na parede hospedeira ao perfil da parede embutida.
/// </summary>
public static class PerfilVao
{
    /// <summary>Retângulo do vão (comprimento × altura) e o sistema local da parede.</summary>
    public sealed record Retangulo(XYZ Origem, XYZ Direcao, double Comprimento, double Base, double Altura);

    /// <summary>Comprimento, base e altura da parede (pelos parâmetros, independentemente do perfil atual).</summary>
    public static Retangulo? Medidas(Document doc, Wall w)
    {
        if (w.Location is not LocationCurve { Curve: Line linha }) return null;
        var o = linha.GetEndPoint(0);
        var d = new XYZ(linha.Direction.X, linha.Direction.Y, 0);
        if (d.GetLength() < 1e-9) return null;
        d = d.Normalize();
        var nivel = doc.GetElement(w.LevelId) as Level;
        var baseZ = (nivel?.Elevation ?? o.Z) + (w.get_Parameter(BuiltInParameter.WALL_BASE_OFFSET)?.AsDouble() ?? 0);
        double altura;
        var topo = w.get_Parameter(BuiltInParameter.WALL_HEIGHT_TYPE)?.AsElementId();
        if (topo != null && topo != ElementId.InvalidElementId && doc.GetElement(topo) is Level lt)
            altura = lt.Elevation + (w.get_Parameter(BuiltInParameter.WALL_TOP_OFFSET)?.AsDouble() ?? 0) - baseZ;
        else altura = w.get_Parameter(BuiltInParameter.WALL_USER_HEIGHT_PARAM)?.AsDouble() ?? 0;
        if (altura <= 0) return null;
        return new Retangulo(o, d, linha.Length, baseZ, altura);
    }

    /// <summary>Curvas 3D do contorno no plano da parede.</summary>
    public static List<Curve> Curvas(Retangulo r, FormatoVao f, OpcoesFormato op)
    {
        var trechos = FormatosVao.Contorno(f, ParaMm(r.Comprimento), ParaMm(r.Altura), op);
        XYZ P((double U, double V) q)
        {
            var u = Mm(q.U);
            return new XYZ(r.Origem.X + r.Direcao.X * u, r.Origem.Y + r.Direcao.Y * u, r.Base + Mm(q.V));
        }
        var curvas = new List<Curve>();
        foreach (var t in trechos)
            curvas.Add(t.Meio is { } m ? Arc.Create(P(t.Inicio), P(t.Fim), P(m)) : Line.CreateBound(P(t.Inicio), P(t.Fim)));
        return curvas;
    }

    /// <summary>Aplica o formato à parede (fora de transação). Retorna o problema, ou nulo se deu certo.</summary>
    public static string? Aplicar(Document doc, Wall w, FormatoVao f, OpcoesFormato op)
    {
        if (!w.CanHaveProfileSketch()) return "esta parede não aceita perfil (parede curva, inclinada ou parede cortina antiga)";
        var r = Medidas(doc, w);
        if (r == null) return "não foi possível ler o comprimento e a altura da parede";
        List<Curve> curvas;
        try { curvas = Curvas(r, f, op); }
        catch (Exception ex) { return ex.Message; }

        // garante o esboço do perfil (paredes ainda retangulares não têm)
        if (w.SketchId == ElementId.InvalidElementId)
        {
            var ok = ColetorFalhas.Executar(doc, "perfil da parede", true, () =>
            {
                w.CreateProfileSketch();
                doc.Regenerate();
            }, out var c0);
            if (!ok) return "o Revit não criou o perfil da parede: " + string.Join("; ", c0.Erros);
        }
        if (doc.GetElement(w.SketchId) is not Sketch sketch) return "perfil da parede não encontrado";

        using var escopo = new SketchEditScope(doc, "Vetra: formato do vão");
        escopo.Start(sketch.Id);
        try
        {
            using (var t = new Transaction(doc, "Vetra: contorno do vão"))
            {
                t.Start();
                var antigas = sketch.GetAllElements().Where(id => doc.GetElement(id) is CurveElement).ToList();
                if (antigas.Count > 0) doc.Delete(antigas);
                foreach (var c in curvas) doc.Create.NewModelCurve(c, sketch.SketchPlane);
                t.Commit();
            }
            var coletor = new ColetorFalhas(false);
            escopo.Commit(coletor);
            return coletor.Erros.Count > 0 ? "o Revit recusou o contorno: " + string.Join("; ", coletor.Erros.Distinct()) : null;
        }
        catch (Exception ex)
        {
            if (escopo.IsActive) escopo.Cancel();
            return ex.Message;
        }
    }

    /// <summary>O painel do tipo é o painel vazio do sistema (recorte limpo em qualquer formato)?</summary>
    public static bool PainelVazio(Document doc, WallType t)
    {
        var id = t.get_Parameter(BuiltInParameter.AUTO_PANEL_WALL)?.AsElementId();
        return id != null && doc.GetElement(id) is PanelType p && EhVazio(p);
    }

    public static bool EhVazio(PanelType p)
    {
        var n = Texto.SemAcentos(p.Name + " " + p.FamilyName).ToLowerInvariant();
        return n.Contains("empty") || n.Contains("vazio") || n.Contains("vazia");
    }

    /// <summary>Painel vazio do sistema, se existir no projeto.</summary>
    public static PanelType? Vazio(Document doc) =>
        new FilteredElementCollector(doc).OfClass(typeof(PanelType)).Cast<PanelType>().FirstOrDefault(EhVazio);
}
