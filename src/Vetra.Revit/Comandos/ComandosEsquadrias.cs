using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using Autodesk.Revit.UI.Selection;
using Vetra.Core.Catalogo;
using Vetra.Core.Especificacao;
using Vetra.Core.Modelo;
using Vetra.Revit.Motor;
using Vetra.Revit.UI;

namespace Vetra.Revit.Comandos;

/// <summary>Abre o criador de esquadrias personalizadas e gera a família.</summary>
[Transaction(TransactionMode.Manual)]
public sealed class CmdCriador : IExternalCommand
{
    public Result Execute(ExternalCommandData data, ref string message, ElementSet elements)
    {
        try
        {
            var cfg = ConfiguracaoVetra.Carregar();
            var janela = new JanelaCriador(cfg);
            Execucao.Dono(janela, data.Application);
            if (janela.ShowDialog() != true || janela.Resultado == null) return Result.Cancelled;
            cfg.PastaSaida = janela.PastaSaida;
            cfg.CarregarNoProjeto = janela.Carregar;
            cfg.Salvar();
            Execucao.Gerar(data.Application, new[] { janela.Resultado }, cfg.PastaSaida, cfg.CarregarNoProjeto);
            return Result.Succeeded;
        }
        catch (Exception ex)
        {
            return Execucao.Erro("Criador de esquadrias", ex, ref message);
        }
    }
}

[Transaction(TransactionMode.Manual)]
public sealed class CmdGuardaCorpo : CmdGeradorBase { protected override CategoriaVetra? Filtro => CategoriaVetra.GuardaCorpo; }

/// <summary>Elementos de parede cortina que podem ser substituídos (painéis e esquadrias já colocadas; montantes não).</summary>
internal sealed class FiltroPainelCortina : ISelectionFilter
{
    public bool AllowElement(Element e) => CortinaVetra.EhPainel(e);
    public bool AllowReference(Reference r, XYZ p) => false;
}

internal static class CortinaVetra
{
    public static bool EhPainel(Element e) =>
        e is FamilyInstance fi && fi.Host is Wall w && w.CurtainGrid != null && fi.Category?.BuiltInCategory != BuiltInCategory.OST_CurtainWallMullions;

    public static (double Largura, double Altura) Medidas(Element e)
    {
        double? Par(params BuiltInParameter[] bips)
        {
            foreach (var b in bips)
            {
                var p = e.get_Parameter(b) ?? (e is FamilyInstance fi ? fi.Symbol?.get_Parameter(b) : null);
                if (p is { HasValue: true, StorageType: StorageType.Double } && p.AsDouble() > 1e-6) return p.AsDouble() * 304.8;
            }
            return null;
        }
        return (Par(BuiltInParameter.CURTAIN_WALL_PANELS_WIDTH, BuiltInParameter.DOOR_WIDTH, BuiltInParameter.WINDOW_WIDTH, BuiltInParameter.FAMILY_WIDTH_PARAM) ?? 0,
            Par(BuiltInParameter.CURTAIN_WALL_PANELS_HEIGHT, BuiltInParameter.DOOR_HEIGHT, BuiltInParameter.WINDOW_HEIGHT, BuiltInParameter.FAMILY_HEIGHT_PARAM) ?? 0);
    }

    public static ElementId? Material(Element? e)
    {
        var p = e?.get_Parameter(BuiltInParameter.MATERIAL_ID_PARAM);
        return p is { StorageType: StorageType.ElementId } && p.AsElementId() != ElementId.InvalidElementId ? p.AsElementId() : null;
    }

    public static ElementId? MaterialVidro(Document doc, Element painel) => Material(painel) ?? Material(doc.GetElement(painel.GetTypeId()));

    public static ElementId? MaterialMontante(Document doc, Wall w)
    {
        foreach (var id in w.CurtainGrid?.GetMullionIds() ?? new List<ElementId>())
        {
            var m = doc.GetElement(id);
            var mat = Material(m) ?? Material(m == null ? null : doc.GetElement(m.GetTypeId()));
            if (mat != null) return mat;
        }
        return null;
    }

    public static string? ProblemaNoTamanho(Receita r, double largura, double altura) => Cortina.ProblemaNoTamanho(r, largura, altura);

    public static Parameter? Parametro(Element e, ConfiguracaoVetra cfg, string nome) =>
        e.LookupParameter(cfg.NomeParametro(nome)) ?? e.LookupParameter(nome);

    public static bool Definir(Element e, ConfiguracaoVetra cfg, string nome, ElementId valor)
    {
        var p = Parametro(e, cfg, nome);
        if (p == null || p.IsReadOnly || p.StorageType != StorageType.ElementId) return false;
        return p.Set(valor);
    }

    public static bool Definir(Element e, ConfiguracaoVetra cfg, string nome, string valor)
    {
        var p = Parametro(e, cfg, nome);
        if (p == null || p.IsReadOnly || p.StorageType != StorageType.String) return false;
        return p.Set(valor);
    }

    public static List<Element> Selecionar(UIDocument uidoc, string instrucao)
    {
        var doc = uidoc.Document;
        var pre = uidoc.Selection.GetElementIds().Select(doc.GetElement).Where(e => e != null && EhPainel(e)).ToList();
        if (pre.Count > 0) return pre!;
        var refs = uidoc.Selection.PickObjects(ObjectType.Element, new FiltroPainelCortina(), instrucao);
        return refs.Select(r => doc.GetElement(r)).Where(e => e != null).ToList();
    }
}

/// <summary>
/// Substitui painéis selecionados de paredes cortina por portas, janelas ou painéis Vetra (troca de tipo do painel),
/// copiando os materiais da cortina e guardando o tipo original para restauração.
/// </summary>
[Transaction(TransactionMode.Manual)]
public sealed class CmdEsquadriaCortina : IExternalCommand
{
    public Result Execute(ExternalCommandData data, ref string message, ElementSet elements)
    {
        var uidoc = data.Application.ActiveUIDocument;
        var doc = uidoc?.Document;
        if (uidoc == null || doc == null || doc.IsFamilyDocument)
        {
            TaskDialog.Show("Vetra", "Abra um projeto com parede cortina.");
            return Result.Cancelled;
        }
        try
        {
            List<Element> paineis;
            try
            {
                paineis = CortinaVetra.Selecionar(uidoc, "Selecione os painéis da parede cortina que vão virar porta ou janela e clique em Concluir");
            }
            catch (Autodesk.Revit.Exceptions.OperationCanceledException)
            {
                return Result.Cancelled;
            }
            if (paineis.Count == 0)
            {
                TaskDialog.Show("Vetra", "Nenhum painel de parede cortina selecionado.");
                return Result.Cancelled;
            }
            var (l, a) = CortinaVetra.Medidas(paineis[0]);
            var paredes = paineis.Select(p => ((FamilyInstance)p).Host.Id).Distinct().Count();
            var tamanhos = paineis.Select(CortinaVetra.Medidas).Select(m => $"{m.Largura:0} x {m.Altura:0}").Distinct().Take(4).ToList();
            var resumo = $"{paineis.Count} painel(is) em {paredes} parede(s) cortina — medidas: {string.Join(", ", tamanhos)} mm{(tamanhos.Count == 4 ? "..." : "")}";
            var familias = new FilteredElementCollector(doc).OfClass(typeof(Family)).Cast<Family>().Select(f => f.Name).ToHashSet();

            var cfg = ConfiguracaoVetra.Carregar();
            var janela = new JanelaCortina(cfg, resumo, l, a, familias);
            Execucao.Dono(janela, data.Application);
            if (janela.ShowDialog() != true || janela.Escolha == null) return Result.Cancelled;
            var spec = janela.Escolha.Spec;
            var nome = string.IsNullOrWhiteSpace(spec.NomeFamilia) ? spec.Aplicar().Nome : spec.NomeFamilia!.Trim();
            spec.NomeFamilia = nome;

            // confere, antes de trocar, se o modelo cabe em cada tamanho de painel (medidas fixas maiores que a célula
            // impediriam a família de regenerar e o Revit poderia apagar o elemento)
            var receita = spec.Aplicar();
            var cabe = new Dictionary<(long, long), string?>();
            var falhas = new List<string>();
            var validos = new List<Element>();
            foreach (var el in paineis)
            {
                var (pl, pa) = CortinaVetra.Medidas(el);
                var chave = ((long)Math.Round(pl), (long)Math.Round(pa));
                if (!cabe.TryGetValue(chave, out var erro))
                {
                    erro = pl <= 0 || pa <= 0 ? "não foi possível ler a largura e a altura do painel" : CortinaVetra.ProblemaNoTamanho(receita, pl, pa);
                    cabe[chave] = erro;
                }
                if (erro == null) validos.Add(el);
                else falhas.Add($"Elemento {el.Id} ({pl:0} x {pa:0} mm): {erro}");
            }
            if (validos.Count == 0)
            {
                TaskDialog.Show("Vetra", $"O modelo '{nome}' não cabe nos painéis selecionados:\n\n" + string.Join("\n", falhas.Take(15)));
                return Result.Cancelled;
            }
            paineis = validos;

            // família no projeto (gera e carrega se preciso)
            var nomeArquivo = Texto.NomeArquivo(receita.Nome);
            var familia = new FilteredElementCollector(doc).OfClass(typeof(Family)).Cast<Family>().FirstOrDefault(f => f.Name == nome || f.Name == nomeArquivo);
            if (familia == null || janela.Regerar)
            {
                var log = new GeradorFamilia(data.Application.Application, cfg).Gerar(spec, cfg.PastaSaida);
                if (log.Arquivo == null)
                {
                    var rel = new JanelaRelatorio("Vetra — falha ao gerar a esquadria", GeradorFamilia.Relatorio(new[] { log }), cfg.PastaSaida);
                    Execucao.Dono(rel, data.Application);
                    rel.ShowDialog();
                    return Result.Failed;
                }
                familia = GeradorFamilia.Carregar(doc, log.Arquivo, log);
            }
            var simbolo = familia?.GetFamilySymbolIds().Select(doc.GetElement).OfType<FamilySymbol>().FirstOrDefault();
            if (simbolo == null)
            {
                TaskDialog.Show("Vetra", $"A família '{nome}' não tem tipos no projeto.");
                return Result.Failed;
            }

            var aplicados = 0;
            ColetorFalhas.Executar(doc, "esquadria na parede cortina", false, () =>
            {
                if (!simbolo.IsActive) simbolo.Activate();
                doc.Regenerate();
                foreach (var el in paineis)
                {
                    try
                    {
                        if (el.GetTypeId() == simbolo.Id) continue;
                        var parede = (Wall)((FamilyInstance)el).Host;
                        var vidro = CortinaVetra.MaterialVidro(doc, el);
                        var montante = CortinaVetra.MaterialMontante(doc, parede);
                        // guarda o painel original (se o elemento já é uma esquadria Vetra, mantém o original dela)
                        var original = CortinaVetra.Parametro(el, cfg, Cortina.ParametroPainelOriginal)?.AsString();
                        if (string.IsNullOrWhiteSpace(original)) original = el.GetTypeId().Value.ToString(CultureInfo.InvariantCulture);
                        var retorno = el.ChangeTypeId(simbolo.Id);
                        Element? novo = retorno != ElementId.InvalidElementId ? doc.GetElement(retorno) : null;
                        if (novo is not FamilyInstance) novo = el.IsValidObject ? el : null;
                        if (novo == null) throw new InvalidOperationException("o Revit não devolveu o elemento após a troca de tipo.");
                        if (novo.GetTypeId() != simbolo.Id) throw new InvalidOperationException("o Revit não aceitou este tipo neste painel.");
                        CortinaVetra.Definir(novo, cfg, Cortina.ParametroPainelOriginal, original!);
                        if (janela.CopiarMateriais)
                        {
                            if (vidro != null) CortinaVetra.Definir(novo, cfg, "Material_Vidro", vidro);
                            if (montante != null)
                                foreach (var n in new[] { "Material_Marco", "Material_Batente", "Material_Quadro" })
                                    CortinaVetra.Definir(novo, cfg, n, montante);
                        }
                        aplicados++;
                    }
                    catch (Exception ex)
                    {
                        falhas.Add($"Elemento {el.Id}: {ex.Message}");
                    }
                }
                if (aplicados == 0) throw new InvalidOperationException("nenhum painel foi substituído.");
            }, out var coletor);
            if (coletor.Erros.Count > 0 && aplicados > 0) falhas.AddRange(coletor.Erros.Select(e => "Revit: " + e));
            var texto = $"{aplicados} de {paineis.Count + falhas.Count(f => f.Contains(" mm): "))} painel(is) substituído(s) por '{nome}'.";
            if (falhas.Count > 0) texto += "\n\nNão aplicados:\n" + string.Join("\n", falhas.Take(20));
            if (coletor.Avisos.Count > 0) texto += "\n\nAvisos do Revit:\n" + string.Join("\n", coletor.Avisos.Distinct().Take(10));
            TaskDialog.Show("Vetra — esquadria na parede cortina", texto);
            return aplicados > 0 ? Result.Succeeded : Result.Failed;
        }
        catch (Exception ex)
        {
            return Execucao.Erro("Esquadria na cortina", ex, ref message);
        }
    }
}

/// <summary>Volta esquadrias aplicadas na parede cortina para o painel original (ou para o painel padrão do tipo de parede).</summary>
[Transaction(TransactionMode.Manual)]
public sealed class CmdRestaurarPainel : IExternalCommand
{
    public Result Execute(ExternalCommandData data, ref string message, ElementSet elements)
    {
        var uidoc = data.Application.ActiveUIDocument;
        var doc = uidoc?.Document;
        if (uidoc == null || doc == null || doc.IsFamilyDocument) return Result.Cancelled;
        try
        {
            List<Element> sel;
            try { sel = CortinaVetra.Selecionar(uidoc, "Selecione as esquadrias da parede cortina que voltam a ser painel e clique em Concluir"); }
            catch (Autodesk.Revit.Exceptions.OperationCanceledException) { return Result.Cancelled; }
            var cfg = ConfiguracaoVetra.Carregar();
            var feitos = 0;
            var falhas = new List<string>();
            ColetorFalhas.Executar(doc, "restaurar painel da cortina", false, () =>
            {
                foreach (var el in sel)
                {
                    try
                    {
                        var texto = CortinaVetra.Parametro(el, cfg, Cortina.ParametroPainelOriginal)?.AsString();
                        ElementId? destino = null;
                        if (long.TryParse(texto, NumberStyles.Integer, CultureInfo.InvariantCulture, out var v) && doc.GetElement(new ElementId(v)) is ElementType) destino = new ElementId(v);
                        if (destino == null && ((FamilyInstance)el).Host is Wall w)
                        {
                            var p = doc.GetElement(w.GetTypeId())?.get_Parameter(BuiltInParameter.AUTO_PANEL_WALL);
                            if (p is { StorageType: StorageType.ElementId } && p.AsElementId() != ElementId.InvalidElementId) destino = p.AsElementId();
                        }
                        if (destino == null) throw new InvalidOperationException("tipo do painel original desconhecido.");
                        if (el.GetTypeId() == destino) continue;
                        el.ChangeTypeId(destino);
                        feitos++;
                    }
                    catch (Exception ex)
                    {
                        falhas.Add($"Elemento {el.Id}: {ex.Message}");
                    }
                }
                if (feitos == 0) throw new InvalidOperationException("nenhum painel foi restaurado.");
            }, out _);
            TaskDialog.Show("Vetra", $"{feitos} painel(is) restaurado(s)." + (falhas.Count > 0 ? "\n\n" + string.Join("\n", falhas.Take(20)) : ""));
            return Result.Succeeded;
        }
        catch (Exception ex)
        {
            return Execucao.Erro("Restaurar painel", ex, ref message);
        }
    }
}
