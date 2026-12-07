using System;
using System.Collections.Generic;
using System.Linq;
using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using Vetra.Core.Catalogo;
using Vetra.Core.Especificacao;
using Vetra.Revit.Motor;
using Vetra.Revit.UI;

namespace Vetra.Revit.Comandos;

/// <summary>
/// Atualiza todas as famílias Vetra do projeto para a versão instalada: lê a especificação gravada em cada família,
/// regenera (com as melhorias da versão) e recarrega no lugar, mantendo as instâncias.
/// </summary>
[Transaction(TransactionMode.Manual)]
public sealed class CmdAtualizarFamilias : IExternalCommand
{
    public Result Execute(ExternalCommandData data, ref string message, ElementSet elements)
    {
        var doc = data.Application.ActiveUIDocument?.Document;
        if (doc == null || doc.IsFamilyDocument)
        {
            TaskDialog.Show("Vetra", "Abra um projeto.");
            return Result.Cancelled;
        }
        try
        {
            var porFamilia = InspecaoProjeto.SimbolosVetra(doc).GroupBy(s => s.Family.Id).Select(g => g.First()).ToList();
            var specs = new List<EspecificacaoFamilia>();
            var antigas = 0;
            var ignoradas = new List<string>();
            foreach (var s in porFamilia)
            {
                var json = InspecaoProjeto.LerEspecificacao(s);
                if (string.IsNullOrEmpty(json)) continue;
                EspecificacaoFamilia spec;
                try { spec = EspecificacaoFamilia.DeJson(json!); }
                catch { ignoradas.Add(s.Family.Name); continue; }
                if (spec.Grade == null && !CatalogoVetra.Itens.Any(i => i.Id == spec.ReceitaId))
                {
                    ignoradas.Add($"{s.Family.Name} (modelo {spec.ReceitaId} saiu do catálogo)");
                    continue;
                }
                if (spec.Versao != CatalogoVetra.Versao) antigas++;
                spec.NomeFamilia = s.Family.Name;
                if (spec.Grade != null) spec.Grade.Nome = s.Family.Name;
                specs.Add(spec);
            }
            if (specs.Count == 0)
            {
                TaskDialog.Show("Vetra", "Nenhuma família Vetra com especificação gravada neste projeto." +
                                         (ignoradas.Count > 0 ? "\n\nIgnoradas:\n" + string.Join("\n", ignoradas) : ""));
                return Result.Cancelled;
            }
            var td = new TaskDialog("Vetra — atualizar famílias")
            {
                MainInstruction = $"Atualizar {specs.Count} família(s) Vetra para a versão {CatalogoVetra.Versao}?",
                MainContent = $"{antigas} foram geradas por versões anteriores. Cada família é regenerada a partir da especificação gravada nela " +
                              "e recarregada no lugar (as instâncias e os valores de instância são mantidos). Famílias sem mudança são reaproveitadas do cache." +
                              (ignoradas.Count > 0 ? "\n\nNão serão atualizadas:\n" + string.Join("\n", ignoradas.Take(10)) : ""),
                CommonButtons = TaskDialogCommonButtons.Ok | TaskDialogCommonButtons.Cancel,
            };
            if (td.Show() != TaskDialogResult.Ok) return Result.Cancelled;
            var cfg = ConfiguracaoVetra.Carregar();
            Execucao.Gerar(data.Application, specs, cfg.PastaSaida, carregar: true);
            return Result.Succeeded;
        }
        catch (Exception ex)
        {
            JanelaVetra.Registrar(ex);
            return Execucao.Erro("Atualizar famílias", ex, ref message);
        }
    }
}

/// <summary>Numera portas e janelas do projeto (marca): P01, P02... e J01, J02..., por pavimento e da esquerda para a direita.</summary>
[Transaction(TransactionMode.Manual)]
public sealed class CmdNumerar : IExternalCommand
{
    public Result Execute(ExternalCommandData data, ref string message, ElementSet elements)
    {
        var doc = data.Application.ActiveUIDocument?.Document;
        if (doc == null || doc.IsFamilyDocument)
        {
            TaskDialog.Show("Vetra", "Abra um projeto.");
            return Result.Cancelled;
        }
        try
        {
            var td = new TaskDialog("Vetra — numerar portas e janelas")
            {
                MainInstruction = "Como numerar as marcas de portas e janelas?",
                MainContent = "A ordem é por pavimento (do mais baixo ao mais alto) e, dentro dele, da esquerda para a direita e de baixo para cima na planta. " +
                              "Painéis de parede cortina trocados por esquadrias Vetra também entram.",
                CommonButtons = TaskDialogCommonButtons.Cancel,
            };
            td.AddCommandLink(TaskDialogCommandLinkId.CommandLink1, "Sequência única", "P01, P02... e J01, J02...");
            td.AddCommandLink(TaskDialogCommandLinkId.CommandLink2, "Por pavimento", "P1.01, P1.02... no 1º pavimento, P2.01... no 2º (térreo = 1)");
            td.AddCommandLink(TaskDialogCommandLinkId.CommandLink3, "Por tipo", "Mesma marca para o mesmo tipo: P1, P2... e J1, J2... (marca de tipo)");
            var r = td.Show();
            if (r is not (TaskDialogResult.CommandLink1 or TaskDialogResult.CommandLink2 or TaskDialogResult.CommandLink3)) return Result.Cancelled;

            var niveis = new FilteredElementCollector(doc).OfClass(typeof(Level)).Cast<Level>().OrderBy(l => l.Elevation).Select(l => l.Id).ToList();
            var total = 0;
            ColetorFalhas.Executar(doc, "numerar portas e janelas", false, () =>
            {
                foreach (var (cat, prefixo) in new[] { (BuiltInCategory.OST_Doors, "P"), (BuiltInCategory.OST_Windows, "J") })
                {
                    var itens = new FilteredElementCollector(doc).OfCategory(cat).WhereElementIsNotElementType().OfType<FamilyInstance>()
                        .Select(fi => (Fi: fi, Nivel: NivelDe(doc, fi), P: Ponto(fi)))
                        .OrderBy(x => niveis.IndexOf(x.Nivel)).ThenBy(x => Math.Round(x.P.X, 1)).ThenBy(x => Math.Round(x.P.Y, 1))
                        .ToList();
                    if (r == TaskDialogResult.CommandLink3)
                    {
                        var k = 0;
                        foreach (var g in itens.GroupBy(x => x.Fi.Symbol.Id))
                        {
                            k++;
                            var marca = g.First().Fi.Symbol.get_Parameter(BuiltInParameter.WINDOW_TYPE_ID);
                            if (marca is { IsReadOnly: false }) { marca.Set($"{prefixo}{k}"); total++; }
                        }
                        continue;
                    }
                    var porNivel = new Dictionary<ElementId, int>();
                    var seq = 0;
                    foreach (var x in itens)
                    {
                        string marca;
                        if (r == TaskDialogResult.CommandLink2)
                        {
                            porNivel.TryGetValue(x.Nivel, out var n);
                            porNivel[x.Nivel] = ++n;
                            var andar = Math.Max(1, niveis.IndexOf(x.Nivel) + 1);
                            marca = $"{prefixo}{andar}.{n:00}";
                        }
                        else marca = $"{prefixo}{++seq:00}";
                        var p = x.Fi.get_Parameter(BuiltInParameter.ALL_MODEL_MARK);
                        if (p is { IsReadOnly: false }) { p.Set(marca); total++; }
                    }
                }
            }, out var c);
            TaskDialog.Show("Vetra", $"{total} marca(s) definida(s)." + (c.Erros.Count > 0 ? "\n\n" + string.Join("\n", c.Erros.Distinct().Take(8)) : ""));
            return Result.Succeeded;
        }
        catch (Exception ex)
        {
            JanelaVetra.Registrar(ex);
            return Execucao.Erro("Numerar", ex, ref message);
        }
    }

    private static ElementId NivelDe(Document doc, FamilyInstance fi)
    {
        if (fi.LevelId != ElementId.InvalidElementId) return fi.LevelId;
        if (fi.Host is Wall w && w.LevelId != ElementId.InvalidElementId) return w.LevelId;
        return fi.get_Parameter(BuiltInParameter.FAMILY_LEVEL_PARAM)?.AsElementId() ?? ElementId.InvalidElementId;
    }

    private static XYZ Ponto(FamilyInstance fi) => fi.Location switch
    {
        LocationPoint lp => lp.Point,
        _ => fi.get_BoundingBox(null) is { } bb ? (bb.Min + bb.Max) / 2 : XYZ.Zero,
    };
}
