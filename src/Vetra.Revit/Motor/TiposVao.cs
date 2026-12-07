using System;
using System.Collections.Generic;
using System.Linq;
using Autodesk.Revit.DB;
using Vetra.Core.Catalogo;
using Vetra.Core.Modelo;

namespace Vetra.Revit.Motor;

/// <summary>
/// Cria tipos de parede cortina que funcionam como vãos: embutem-se automaticamente na parede hospedeira
/// (recortando-a), sem grades nem montantes, com um painel Vetra de vão (requadro, arco, peitoril...) ocupando tudo.
/// </summary>
public static class TiposVao
{
    public const string Prefixo = "Vetra Vão - ";

    /// <summary>É um vão desenhado como parede cortina (painel da categoria Vão)?</summary>
    public static bool EhVaoCortina(Receita r) => r.Categoria == CategoriaVetra.Vao && r.Modelo == ModeloFamilia.PainelCortina;

    /// <summary>Tipo de parede cortina do projeto usado como base para duplicar.</summary>
    public static WallType? Base(Document doc)
    {
        var cortinas = new FilteredElementCollector(doc).OfClass(typeof(WallType)).Cast<WallType>().Where(w => w.Kind == WallKind.Curtain).ToList();
        return cortinas.FirstOrDefault(w => !w.Name.StartsWith(Prefixo, StringComparison.Ordinal) && Embute(w))
               ?? cortinas.FirstOrDefault(w => !w.Name.StartsWith(Prefixo, StringComparison.Ordinal))
               ?? cortinas.FirstOrDefault();
    }

    private static bool Embute(WallType w) => w.get_Parameter(BuiltInParameter.ALLOW_AUTO_EMBED)?.AsInteger() == 1;

    /// <summary>Nome curto do modelo para o nome do tipo ("Vetra Vão de Passagem em Arco Pleno (Parede Cortina)" → "Passagem em Arco Pleno").</summary>
    public static string NomeCurto(string nomeFamilia)
    {
        var n = nomeFamilia.Replace("Vetra ", "").Replace(" (Parede Cortina)", "").Replace(" em Parede Cortina", "").Trim();
        if (n.StartsWith("Vão de ", StringComparison.Ordinal)) n = n["Vão de ".Length..];
        else if (n.StartsWith("Vão ", StringComparison.Ordinal)) n = n["Vão ".Length..];
        return n.Length == 0 ? nomeFamilia : char.ToUpper(n[0]) + n[1..];
    }

    /// <summary>
    /// Cria ou atualiza um tipo de parede cortina para cada tipo (espessura) da família de painel. Deve ser chamado
    /// dentro de uma transação. Retorna os tipos criados/atualizados.
    /// </summary>
    public static List<WallType> Criar(Document doc, Family painel, Action<string> aviso)
    {
        var criados = new List<WallType>();
        var base_ = Base(doc);
        if (base_ == null)
        {
            aviso("O projeto não tem nenhum tipo de parede cortina para servir de base. Abra um projeto criado de um template " +
                  "arquitetônico (ou copie uma parede cortina de outro projeto) e repita.");
            return criados;
        }
        var existentes = new FilteredElementCollector(doc).OfClass(typeof(WallType)).Cast<WallType>().ToDictionary(w => w.Name, StringComparer.Ordinal);
        var curto = NomeCurto(painel.Name);
        foreach (var simbolo in painel.GetFamilySymbolIds().Select(doc.GetElement).OfType<FamilySymbol>().OrderBy(s => s.Name, StringComparer.Ordinal))
        {
            if (!simbolo.IsActive) simbolo.Activate();
            var espessura = simbolo.Name.StartsWith("Parede ", StringComparison.Ordinal) ? simbolo.Name["Parede ".Length..] : simbolo.Name;
            var nome = $"{Prefixo}{curto} - {espessura}";
            if (!existentes.TryGetValue(nome, out var tipo))
            {
                tipo = (WallType)base_.Duplicate(nome);
                existentes[nome] = tipo;
            }
            Configurar(tipo, simbolo, aviso);
            criados.Add(tipo);
        }
        return criados;
    }

    public const string NomeRecorte = Prefixo + "Recorte";

    /// <summary>
    /// Tipo de parede cortina de recorte puro: embute, sem grades, sem montantes e com o painel vazio do sistema.
    /// É o tipo usado com Formato do vão (arcos, óculo, polígonos): o recorte na parede acompanha o perfil.
    /// </summary>
    public static WallType? CriarRecorte(Document doc, Action<string> aviso)
    {
        var existente = new FilteredElementCollector(doc).OfClass(typeof(WallType)).Cast<WallType>().FirstOrDefault(w => w.Name == NomeRecorte);
        var base_ = existente ?? Base(doc);
        if (base_ == null)
        {
            aviso("O projeto não tem nenhum tipo de parede cortina para servir de base. Copie uma parede cortina de um projeto de template arquitetônico e repita.");
            return null;
        }
        var tipo = existente ?? (WallType)base_.Duplicate(NomeRecorte);
        var vazio = PerfilVao.Vazio(doc);
        if (vazio != null) ConfigurarPainel(tipo, vazio.Id, aviso);
        else if (!PerfilVao.PainelVazio(doc, tipo))
            aviso("O projeto não tem o painel \"Vazio\" (Empty) do sistema. Copie uma parede cortina que use esse painel de um projeto de template " +
                  "arquitetônico (ou o seu tipo \"Abertura\") e repita; sem ele o recorte pode ficar com vidro.");
        return tipo;
    }

    private static void ConfigurarPainel(WallType t, ElementId painel, Action<string> aviso)
    {
        void Int(BuiltInParameter bip, int v)
        {
            var p = t.get_Parameter(bip);
            if (p == null || p.IsReadOnly) return;
            try { p.Set(v); } catch (Exception ex) { aviso($"{t.Name}: {bip} — {ex.Message}"); }
        }
        void Id(BuiltInParameter bip, ElementId v)
        {
            var p = t.get_Parameter(bip);
            if (p == null || p.IsReadOnly) return;
            try { p.Set(v); } catch (Exception ex) { aviso($"{t.Name}: {bip} — {ex.Message}"); }
        }
        Int(BuiltInParameter.ALLOW_AUTO_EMBED, 1);
        Int(BuiltInParameter.SPACING_LAYOUT_VERT, 0);
        Int(BuiltInParameter.SPACING_LAYOUT_HORIZ, 0);
        foreach (var bip in new[]
                 {
                     BuiltInParameter.AUTO_MULLION_INTERIOR_GRID1, BuiltInParameter.AUTO_MULLION_INTERIOR_GRID2,
                     BuiltInParameter.AUTO_MULLION_BORDER1_GRID1, BuiltInParameter.AUTO_MULLION_BORDER2_GRID1,
                     BuiltInParameter.AUTO_MULLION_BORDER1_GRID2, BuiltInParameter.AUTO_MULLION_BORDER2_GRID2,
                 })
            Id(bip, ElementId.InvalidElementId);
        Id(BuiltInParameter.AUTO_PANEL_WALL, painel);
        // confere se o painel ficou mesmo no tipo
        if (t.get_Parameter(BuiltInParameter.AUTO_PANEL_WALL)?.AsElementId() != painel)
            aviso($"{t.Name}: o Revit não aceitou o painel no tipo de parede cortina.");
    }

    private static void Configurar(WallType t, FamilySymbol painel, Action<string> aviso)
    {
        ConfigurarPainel(t, painel.Id, aviso);
        var comentarioTipo = t.get_Parameter(BuiltInParameter.ALL_MODEL_TYPE_COMMENTS);
        if (comentarioTipo is { IsReadOnly: false })
            comentarioTipo.Set("Vetra: desenhe com Parede sobre a parede hospedeira. Comprimento = largura do vão; altura desconectada = altura; deslocamento da base = peitoril.");
    }
}
