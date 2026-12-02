using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Vetra.Core.Catalogo;
using Vetra.Core.Modelo;
using Vetra.Core.Validacao;

namespace Vetra.Core.Especificacao;

/// <summary>
/// Especificação de uma família: receita do catálogo + valores alterados + lista de tipos.
/// Serializada em JSON e gravada dentro da família (parâmetro Vetra_Especificacao) para permitir edição posterior.
/// </summary>
public sealed class EspecificacaoFamilia
{
    public string ReceitaId { get; set; } = "";
    public string? NomeFamilia { get; set; }
    public string Versao { get; set; } = CatalogoVetra.Versao;
    /// <summary>Valores padrão alterados (parâmetros numéricos, sim/não = 0/1).</summary>
    public Dictionary<string, double> Valores { get; set; } = new(StringComparer.Ordinal);
    /// <summary>Valores de texto e nomes de materiais.</summary>
    public Dictionary<string, string> Textos { get; set; } = new(StringComparer.Ordinal);
    /// <summary>Tipos da família; nulo = tipos padrão da receita.</summary>
    public List<TipoFamilia>? Tipos { get; set; }
    /// <summary>Esquadria personalizada (criador de esquadrias); quando presente, substitui a receita do catálogo.</summary>
    public Esquadrias.GradeEsquadria? Grade { get; set; }
    /// <summary>Parâmetros construtivos que o usuário quer continuar editando na família (fora do conjunto essencial).</summary>
    public List<string>? Editaveis { get; set; }

    private static readonly JsonSerializerOptions Opcoes = new()
    {
        WriteIndented = false,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        Converters = { new JsonStringEnumConverter() },
    };

    public string ParaJson(bool indentado = false) =>
        JsonSerializer.Serialize(this, new JsonSerializerOptions(Opcoes) { WriteIndented = indentado });

    public static EspecificacaoFamilia DeJson(string json) =>
        JsonSerializer.Deserialize<EspecificacaoFamilia>(json, Opcoes) ?? throw new InvalidDataException("Especificação vazia.");

    /// <summary>Especificação equivalente aos padrões da receita.</summary>
    public static EspecificacaoFamilia Padrao(Receita r) => new() { ReceitaId = r.Id, NomeFamilia = r.Nome };

    /// <summary>Especificação de uma esquadria personalizada.</summary>
    public static EspecificacaoFamilia DeGrade(Esquadrias.GradeEsquadria g) =>
        new() { ReceitaId = Esquadrias.ConstrutorGrade.IdPersonalizada, NomeFamilia = g.Nome, Grade = g.Copiar() };

    /// <summary>Cria a receita do catálogo e aplica esta especificação.</summary>
    public Receita Aplicar()
    {
        var r = Grade != null
            ? CatalogoVetra.Finalizar(Esquadrias.ConstrutorGrade.ParaReceita(Grade))
            : CatalogoVetra.Criar(ReceitaId);
        if (!string.IsNullOrWhiteSpace(NomeFamilia)) r.Nome = NomeFamilia!.Trim();
        foreach (var (nome, valor) in Valores)
        {
            var p = r.Parametro(nome) ?? throw new InvalidDataException($"Parâmetro '{nome}' não existe em {r.Id}.");
            if (p.Formula != null) throw new InvalidDataException($"Parâmetro '{nome}' é calculado por fórmula.");
            p.Padrao = valor;
        }
        foreach (var (nome, texto) in Textos)
        {
            var p = r.Parametro(nome) ?? throw new InvalidDataException($"Parâmetro '{nome}' não existe em {r.Id}.");
            p.PadraoTexto = texto;
        }
        if (Tipos is { Count: > 0 })
        {
            r.Tipos.Clear();
            r.Tipos.AddRange(Tipos.Select(t => new TipoFamilia { Nome = t.Nome, Valores = new Dictionary<string, double>(t.Valores, StringComparer.Ordinal) }));
        }
        return r;
    }

    /// <summary>Aplica e valida; retorna a receita e a lista de problemas encontrados.</summary>
    public (Receita Receita, List<string> Erros) AplicarEValidar()
    {
        var r = Aplicar();
        return (r, ValidadorReceita.Validar(r));
    }
}

/// <summary>Importação e exportação da tabela de tipos em CSV (separador ; ou , e decimal . ou ,).</summary>
public static class CsvTipos
{
    public static string Exportar(Receita r, IEnumerable<string> colunas)
    {
        var cols = colunas.ToList();
        var sb = new StringBuilder();
        sb.AppendLine("Nome;" + string.Join(";", cols));
        foreach (var t in r.Tipos)
        {
            var a = AvaliacaoReceita.Avaliar(r, t);
            sb.Append(Escapar(t.Nome));
            foreach (var c in cols)
            {
                sb.Append(';');
                sb.Append(a.Numero(c).ToString("0.###", CultureInfo.InvariantCulture));
            }
            sb.AppendLine();
        }
        return sb.ToString();
    }

    public static List<TipoFamilia> Importar(string csv, Receita r)
    {
        var linhas = csv.Replace("\r", "").Split('\n', StringSplitOptions.RemoveEmptyEntries).Where(l => l.Trim().Length > 0).ToList();
        if (linhas.Count < 2) throw new InvalidDataException("O CSV precisa de cabeçalho e ao menos um tipo.");
        var sep = linhas[0].Contains(';') ? ';' : linhas[0].Contains('\t') ? '\t' : ',';
        var cab = Dividir(linhas[0], sep).Select(c => c.Trim()).ToList();
        if (!cab[0].Equals("Nome", StringComparison.OrdinalIgnoreCase)) throw new InvalidDataException("A primeira coluna deve ser 'Nome'.");
        foreach (var c in cab.Skip(1))
        {
            var p = r.Parametro(c) ?? throw new InvalidDataException($"Coluna '{c}' não é parâmetro de {r.Id}.");
            if (!p.PodeEditar) throw new InvalidDataException($"Coluna '{c}' é calculada por fórmula.");
        }
        var tipos = new List<TipoFamilia>();
        foreach (var linha in linhas.Skip(1))
        {
            var cel = Dividir(linha, sep);
            var t = new TipoFamilia { Nome = cel[0].Trim() };
            if (t.Nome.Length == 0) throw new InvalidDataException("Tipo sem nome no CSV.");
            for (var i = 1; i < cab.Count && i < cel.Count; i++)
            {
                var s = cel[i].Trim();
                if (s.Length == 0) continue;
                if (sep != ',') s = s.Replace(',', '.');
                if (!double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out var v))
                    throw new InvalidDataException($"Valor inválido '{cel[i]}' em {t.Nome}/{cab[i]}.");
                t.Valores[cab[i]] = v;
            }
            tipos.Add(t);
        }
        return tipos;
    }

    private static string Escapar(string s) => s.Contains(';') || s.Contains('"') ? "\"" + s.Replace("\"", "\"\"") + "\"" : s;

    private static List<string> Dividir(string linha, char sep)
    {
        var r = new List<string>();
        var sb = new StringBuilder();
        var aspas = false;
        for (var i = 0; i < linha.Length; i++)
        {
            var c = linha[i];
            if (c == '"')
            {
                if (aspas && i + 1 < linha.Length && linha[i + 1] == '"') { sb.Append('"'); i++; }
                else aspas = !aspas;
            }
            else if (c == sep && !aspas) { r.Add(sb.ToString()); sb.Clear(); }
            else sb.Append(c);
        }
        r.Add(sb.ToString());
        return r;
    }
}
