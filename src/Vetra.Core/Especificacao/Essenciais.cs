using System.Text.RegularExpressions;
using Vetra.Core.Modelo;

namespace Vetra.Core.Especificacao;

/// <summary>Opção de um parâmetro de escolha ("1 lisa, 2 com visor, ...").</summary>
public sealed record OpcaoEscolha(int Valor, string Rotulo);

/// <summary>Parâmetros de uma receita organizados para a tela simples do gerador.</summary>
public sealed class ParametrosEssenciais
{
    /// <summary>Medidas principais (largura, altura, peitoril...).</summary>
    public List<Parametro> Dimensoes { get; } = new();
    /// <summary>Escolhas de desenho com lista de opções (tipo de folha, maçaneta, preenchimento...).</summary>
    public List<(Parametro Parametro, List<OpcaoEscolha> Opcoes)> Escolhas { get; } = new();
    /// <summary>Peças opcionais (sim/não): guarnição, soleira, bandeira, fechadura...</summary>
    public List<Parametro> Pecas { get; } = new();
    public List<Parametro> Materiais { get; } = new();
    /// <summary>Todo o resto (aba "Avançado").</summary>
    public List<Parametro> Avancados { get; } = new();
}

public static partial class Essenciais
{
    [GeneratedRegex(@"(?:^|[,:;]\s*)(\d+)\s*(?:[=\-–:]\s*)?([^,;:.]+?)(?=\s*(?:[,;.]|$))")]
    private static partial Regex Item();

    /// <summary>Opções de um parâmetro inteiro descritas no formato "1 lisa, 2 com visor, ..."; nulo se não for uma escolha.</summary>
    public static List<OpcaoEscolha>? Opcoes(Parametro p)
    {
        if (p.Tipo != TipoParametro.Inteiro || p.Formula != null || string.IsNullOrWhiteSpace(p.Descricao) || p.Minimo is not { } min || p.Maximo is not { } max)
            return null;
        var itens = Item().Matches(p.Descricao!)
            .Select(m => new OpcaoEscolha(int.Parse(m.Groups[1].Value), m.Groups[2].Value.Trim()))
            .Where(o => o.Rotulo.Length > 0 && !char.IsDigit(o.Rotulo[0]))
            .GroupBy(o => o.Valor).Select(g => g.First())
            .OrderBy(o => o.Valor).ToList();
        // escolha de verdade: cobre toda a faixa permitida
        if (itens.Count < 2 || itens[0].Valor != (int)min || itens[^1].Valor != (int)max || itens.Count != (int)(max - min) + 1) return null;
        return itens.Select(o => o with { Rotulo = char.ToUpper(o.Rotulo[0]) + o.Rotulo[1..] }).ToList();
    }

    public static ParametrosEssenciais Classificar(Receita r)
    {
        var e = new ParametrosEssenciais();
        foreach (var p in r.Parametros.Where(p => p.PodeEditar && p.Grupo != GrupoParametro.Interno))
        {
            if (p.Grupo == GrupoParametro.Dimensoes && p.Tipo is TipoParametro.Comprimento or TipoParametro.Angulo) e.Dimensoes.Add(p);
            else if (Opcoes(p) is { } ops) e.Escolhas.Add((p, ops));
            else if (p.Tipo == TipoParametro.SimNao && p.Grupo == GrupoParametro.Visibilidade) e.Pecas.Add(p);
            else if (p.Tipo == TipoParametro.Material) e.Materiais.Add(p);
            else e.Avancados.Add(p);
        }
        return e;
    }

    /// <summary>Nome legível do parâmetro ("Folha_Ativa_Largura" → "Folha ativa largura").</summary>
    public static string Rotulo(string nome)
    {
        var t = nome.Replace('_', ' ');
        t = Regex.Replace(t, @"\bMacaneta\b", "Maçaneta");
        t = Regex.Replace(t, @"\bGuarnicao\b", "Guarnição");
        t = Regex.Replace(t, @"\bDobradicas\b", "Dobradiças");
        t = Regex.Replace(t, @"\bAntipanico\b", "Antipânico");
        t = Regex.Replace(t, @"\bMola Aerea\b", "Mola aérea");
        t = Regex.Replace(t, @"\bProtecao\b", "Proteção");
        t = Regex.Replace(t, @"\bBate Maca\b", "Bate-maca");
        t = Regex.Replace(t, @"\bPreenchimento\b", "Preenchimento");
        return t.Length == 0 ? nome : char.ToUpper(t[0]) + t[1..].ToLowerInvariant();
    }

    /// <summary>Tamanhos comuns de mercado para a categoria (largura x altura em mm).</summary>
    public static IReadOnlyList<(double Largura, double Altura)> TamanhosComuns(Receita r)
    {
        var folhas = Math.Max(1, r.Folhas);
        return r.Categoria switch
        {
            CategoriaVetra.Porta when r.Movimento == "Correr" => new[] { (1200.0, 2100.0), (1500, 2100), (1800, 2100), (2000, 2100), (2400, 2200) },
            CategoriaVetra.Porta when folhas >= 2 => new[] { (1200.0, 2100.0), (1400, 2100), (1600, 2100), (1800, 2100), (2000, 2400) },
            CategoriaVetra.Porta => new[] { (600.0, 2100.0), (700, 2100), (800, 2100), (900, 2100), (1000, 2100) },
            CategoriaVetra.Janela => new[] { (600.0, 600.0), (1000, 1000), (1200, 1000), (1200, 1200), (1500, 1200), (2000, 1200) },
            _ => Array.Empty<(double, double)>(),
        };
    }
}
