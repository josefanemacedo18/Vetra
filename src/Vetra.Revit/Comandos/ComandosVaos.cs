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

            if (janela.Desenhar && tipos.Count > 0)
            {
                try { uidoc.PostRequestForElementTypePlacement(tipos[0]); }
                catch { /* o usuário escolhe a ferramenta Parede manualmente */ }
            }
            return tipos.Count > 0 ? Result.Succeeded : Result.Failed;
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
