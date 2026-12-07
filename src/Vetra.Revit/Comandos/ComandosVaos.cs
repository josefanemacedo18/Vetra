using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using Vetra.Core.Catalogo;
using Vetra.Core.Especificacao;
using Vetra.Core.Modelo;
using Vetra.Revit.Motor;
using Vetra.Revit.UI;

namespace Vetra.Revit.Comandos;

/// <summary>
/// Vãos na parede: gera os painéis Vetra de vão e cria tipos de parede cortina que se embutem na parede hospedeira.
/// O vão é desenhado com a ferramenta Parede, como o tipo "Abertura" usado nos escritórios.
/// </summary>
[Transaction(TransactionMode.Manual)]
public sealed class CmdVaoParede : IExternalCommand
{
    public Result Execute(ExternalCommandData data, ref string message, ElementSet elements)
    {
        var uidoc = data.Application.ActiveUIDocument;
        var doc = uidoc?.Document;
        if (uidoc == null || doc == null || doc.IsFamilyDocument)
        {
            TaskDialog.Show("Vetra", "Abra um projeto para criar os tipos de vão.");
            return Result.Cancelled;
        }
        try
        {
            // espessura da parede selecionada (se houver) já vem marcada
            double? espessura = uidoc.Selection.GetElementIds().Select(doc.GetElement).OfType<Wall>()
                .Where(w => w.WallType.Kind == WallKind.Basic).Select(w => (double?)UnitUtils.ConvertFromInternalUnits(w.Width, UnitTypeId.Millimeters))
                .FirstOrDefault();
            var material = uidoc.Selection.GetElementIds().Select(doc.GetElement).OfType<Wall>()
                .Where(w => w.WallType.Kind == WallKind.Basic).Select(w => MaterialAparente(doc, w)).FirstOrDefault(m => m != null);
            var janela = new JanelaVaos(espessura, material);
            Execucao.Dono(janela, data.Application);
            if (janela.ShowDialog() != true) return Result.Cancelled;

            var cfg = ConfiguracaoVetra.Carregar();
            var gerador = new GeradorFamilia(data.Application.Application, cfg);
            var registros = new List<RegistroGeracao>();
            var tipos = new List<WallType>();
            var avisos = new List<string>();
            WallType? recorte = null;
            if (janela.Recorte)
                ColetorFalhas.Executar(doc, "tipo de recorte", false, () => recorte = TiposVao.CriarRecorte(doc, avisos.Add), out _);
            foreach (var id in janela.Modelos)
            {
                var spec = Especificacao(id, janela);
                var log = gerador.Gerar(spec, cfg.PastaSaida);
                registros.Add(log);
                if (log.Arquivo == null) continue;
                var familia = GeradorFamilia.Carregar(doc, log.Arquivo, log);
                if (familia == null) continue;
                ColetorFalhas.Executar(doc, "tipos de vão", false, () => tipos.AddRange(TiposVao.Criar(doc, familia, avisos.Add)), out var c);
                avisos.AddRange(c.Erros);
            }

            var sb = new StringBuilder();
            if (recorte != null)
            {
                sb.AppendLine($"Tipo de recorte puro: {recorte.Name}" + (PerfilVao.PainelVazio(doc, recorte) ? " (painel vazio)." : " — ATENÇÃO: sem painel vazio, veja os avisos."));
                sb.AppendLine("Para arco, óculo, empena, losango e outros formatos: desenhe o vão com esse tipo, selecione e use Vetra › Formato do vão.");
                sb.AppendLine();
            }
            if (tipos.Count > 0)
            {
                sb.AppendLine($"Tipos de parede cortina criados ou atualizados ({tipos.Count}):");
                foreach (var t in tipos) sb.AppendLine("  • " + t.Name);
                sb.AppendLine();
                sb.AppendLine("Como usar: Arquitetura › Parede, escolha um tipo \"Vetra Vão - ...\" e desenhe sobre a parede hospedeira.");
                sb.AppendLine("  - comprimento desenhado = largura do vão;");
                sb.AppendLine("  - Altura desconectada = altura do vão;");
                sb.AppendLine("  - Deslocamento da base = peitoril (0 para passagens).");
                sb.AppendLine("O vão recorta a parede automaticamente e acompanha as alterações (setas, propriedades ou Editar perfil).");
                sb.AppendLine("Use o tipo com a mesma espessura da parede hospedeira para o requadro coincidir com as faces.");
                sb.AppendLine();
            }
            foreach (var a in avisos.Distinct()) sb.AppendLine("Aviso: " + a);
            sb.AppendLine();
            sb.Append(GeradorFamilia.Relatorio(registros));
            var rel = new JanelaRelatorio("Vetra — vãos na parede", sb.ToString(), cfg.PastaSaida);
            Execucao.Dono(rel, data.Application);
            rel.ShowDialog();

            var desenhar = recorte ?? tipos.FirstOrDefault();
            if (janela.Desenhar && desenhar != null)
            {
                try { uidoc.PostRequestForElementTypePlacement(desenhar); }
                catch { /* o usuário escolhe a ferramenta Parede manualmente */ }
            }
            return tipos.Count > 0 || recorte != null ? Result.Succeeded : Result.Failed;
        }
        catch (Exception ex)
        {
            JanelaVetra.Registrar(ex);
            return Execucao.Erro("Vãos", ex, ref message);
        }
    }

    /// <summary>Material da camada externa (acabamento) da parede, para os cantos devolvidos ficarem iguais à parede.</summary>
    private static string? MaterialAparente(Document doc, Wall w)
    {
        try
        {
            var camadas = w.WallType.GetCompoundStructure()?.GetLayers();
            if (camadas == null) return null;
            foreach (var c in camadas.OrderBy(c => c.Function == MaterialFunctionAssignment.Finish1 ? 0 : c.Function == MaterialFunctionAssignment.Structure ? 1 : 2))
                if (doc.GetElement(c.MaterialId) is Material m) return m.Name;
        }
        catch
        {
            // parede sem estrutura composta
        }
        return null;
    }

    /// <summary>Especificação do painel de vão com um tipo por espessura escolhida.</summary>
    internal static EspecificacaoFamilia Especificacao(string id, JanelaVaos j)
    {
        var r = CatalogoVetra.Criar(id);
        var spec = new EspecificacaoFamilia { ReceitaId = id, NomeFamilia = r.Nome };
        if (j.MaterialRequadro.Length > 0) spec.Textos["Material_Requadro"] = j.MaterialRequadro;
        if (j.MaterialParede.Length > 0) spec.Textos["Material_Parede"] = j.MaterialParede;
        if (r.Parametro("Requadro") != null) spec.Valores["Requadro"] = j.Requadro ? 1 : 0;
        spec.Tipos = j.Espessuras.Distinct().OrderBy(e => e)
            .Select(e => new TipoFamilia { Nome = VaosCortina.NomeEspessura(e), Valores = { ["Parede_Espessura"] = e } }).ToList();
        return spec;
    }
}

/// <summary>
/// Formato do vão: aplica arco pleno, abatido, ogival, de três centros, meia-lua, óculo, topo inclinado, empena, trapézio,
/// losango, hexágono, octógono ou cantos arredondados ao perfil das paredes cortina embutidas selecionadas.
/// O Revit ajusta o recorte da parede hospedeira ao perfil. Funciona com os tipos Vetra e com qualquer parede cortina embutida.
/// </summary>
[Transaction(TransactionMode.Manual)]
public sealed class CmdFormatoVao : IExternalCommand
{
    private sealed class FiltroCortina : Autodesk.Revit.UI.Selection.ISelectionFilter
    {
        public bool AllowElement(Element e) => e is Wall { WallType.Kind: WallKind.Curtain };
        public bool AllowReference(Reference r, XYZ p) => false;
    }

    public Result Execute(ExternalCommandData data, ref string message, ElementSet elements)
    {
        var uidoc = data.Application.ActiveUIDocument;
        var doc = uidoc?.Document;
        if (uidoc == null || doc == null || doc.IsFamilyDocument)
        {
            TaskDialog.Show("Vetra", "Abra um projeto.");
            return Result.Cancelled;
        }
        try
        {
            var paredes = uidoc.Selection.GetElementIds().Select(doc.GetElement).OfType<Wall>().Where(w => w.WallType.Kind == WallKind.Curtain).ToList();
            if (paredes.Count == 0)
            {
                try
                {
                    paredes = uidoc.Selection.PickObjects(Autodesk.Revit.UI.Selection.ObjectType.Element, new FiltroCortina(),
                            "Selecione os vãos (paredes cortina embutidas) e clique em Concluir")
                        .Select(r => doc.GetElement(r)).OfType<Wall>().ToList();
                }
                catch (Autodesk.Revit.Exceptions.OperationCanceledException)
                {
                    return Result.Cancelled;
                }
            }
            if (paredes.Count == 0)
            {
                TaskDialog.Show("Vetra", "Nenhuma parede cortina selecionada. Desenhe o vão com o tipo \"Vetra Vão - Recorte\" (ou o seu tipo \"Abertura\") e selecione-o.");
                return Result.Cancelled;
            }
            var m0 = PerfilVao.Medidas(doc, paredes[0]);
            var janela = new JanelaFormatoVao(paredes.Count, m0 == null ? 0 : Unidades.ParaMm(m0.Comprimento), m0 == null ? 0 : Unidades.ParaMm(m0.Altura));
            Execucao.Dono(janela, data.Application);
            if (janela.ShowDialog() != true) return Result.Cancelled;

            var avisos = new List<string>();
            if (janela.TrocarTipo && paredes.Any(w => !PerfilVao.PainelVazio(doc, w.WallType)))
            {
                ColetorFalhas.Executar(doc, "tipo de recorte", false, () =>
                {
                    var recorte = TiposVao.CriarRecorte(doc, avisos.Add);
                    if (recorte == null || !PerfilVao.PainelVazio(doc, recorte)) return;
                    foreach (var w in paredes.Where(w => !PerfilVao.PainelVazio(doc, w.WallType))) w.ChangeTypeId(recorte.Id);
                }, out var ct);
                avisos.AddRange(ct.Erros);
            }

            var certos = 0;
            var falhas = new List<string>();
            foreach (var w in paredes)
            {
                var erro = PerfilVao.Aplicar(doc, w, janela.Formato, janela.Opcoes);
                if (erro == null) certos++;
                else falhas.Add($"Parede {w.Id}: {erro}");
            }
            var sb = new StringBuilder();
            sb.AppendLine($"{certos} de {paredes.Count} vão(s) com formato \"{FormatosVao.Nome(janela.Formato)}\".");
            if (certos > 0) sb.AppendLine("O recorte na parede acompanha o contorno. Se mudar o comprimento ou a altura do vão, aplique o formato de novo.");
            foreach (var f in falhas) sb.AppendLine("• " + f);
            foreach (var a in avisos.Distinct()) sb.AppendLine("Aviso: " + a);
            TaskDialog.Show("Vetra — formato do vão", sb.ToString());
            return certos > 0 ? Result.Succeeded : Result.Failed;
        }
        catch (Exception ex)
        {
            JanelaVetra.Registrar(ex);
            return Execucao.Erro("Formato do vão", ex, ref message);
        }
    }
}
