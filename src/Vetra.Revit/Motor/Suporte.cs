using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Autodesk.Revit.DB;

namespace Vetra.Revit.Motor;

/// <summary>Conversões entre milímetros/graus (núcleo) e unidades internas do Revit (pés/radianos).</summary>
internal static class Unidades
{
    public static double Mm(double mm) => UnitUtils.ConvertToInternalUnits(mm, UnitTypeId.Millimeters);
    public static double ParaMm(double pes) => UnitUtils.ConvertFromInternalUnits(pes, UnitTypeId.Millimeters);
    public static double Graus(double g) => UnitUtils.ConvertToInternalUnits(g, UnitTypeId.Degrees);
    public const double Tol = 1e-5; // pés (~0,003 mm)
}

/// <summary>Registro do que aconteceu na geração de uma família.</summary>
public sealed class RegistroGeracao
{
    public string Familia { get; set; } = "";
    public string? Arquivo { get; set; }
    public List<string> Mensagens { get; } = new();
    public List<string> Avisos { get; } = new();
    public List<string> Erros { get; } = new();
    public int Formas, FormasComRestricoes, FormasSemRestricoes, FormasFalhas;
    public int Planos, PlanosRotulados, PlanosDoModelo;
    /// <summary>Tempo de cada etapa da geração.</summary>
    public List<(string Etapa, TimeSpan Tempo)> Etapas { get; } = new();
    public int Travamentos, TravamentosFalhos;
    public int Simbolos;
    public int Tipos, TiposComFalha;
    public bool Sucesso => Erros.Count == 0 && Arquivo != null;
    /// <summary>Arquivo reaproveitado de uma geração anterior idêntica.</summary>
    public bool DoCache { get; set; }
    public TimeSpan Duracao { get; set; }

    public void Info(string m) => Mensagens.Add(m);
    public void Aviso(string m) => Avisos.Add(m);
    public void Erro(string m) => Erros.Add(m);

    public string Resumo()
    {
        var sb = new StringBuilder();
        sb.AppendLine(DoCache
            ? $"■ {Familia} — sem mudanças, arquivo reaproveitado"
            : $"■ {Familia} — {(Sucesso ? "gerada" : "com erros")} em {Duracao.TotalSeconds:0.0} s");
        if (Arquivo != null) sb.AppendLine($"  Arquivo: {Arquivo}");
        if (DoCache)
        {
            foreach (var m in Mensagens.Skip(1)) sb.AppendLine("  " + m);
            return sb.ToString();
        }
        sb.AppendLine($"  Planos de referência: {Planos} ({PlanosRotulados} com cota paramétrica, {PlanosDoModelo} do template)");
        sb.AppendLine($"  Formas: {Formas} ({FormasComRestricoes} travadas nos planos, {FormasSemRestricoes} sem travamento, {FormasFalhas} falharam)");
        sb.AppendLine($"  Travamentos: {Travamentos} aplicados, {TravamentosFalhos} não aplicados");
        sb.AppendLine($"  Símbolos 2D: {Simbolos}");
        sb.AppendLine($"  Tipos: {Tipos} ({TiposComFalha} com falha no teste de flexibilidade)");
        if (Etapas.Count > 0) sb.AppendLine("  Tempos: " + string.Join(", ", Etapas.Select(e => $"{e.Etapa} {e.Tempo.TotalSeconds:0.0} s")));
        foreach (var e in Erros) sb.AppendLine("  ERRO: " + e);
        foreach (var a in Avisos.Take(40)) sb.AppendLine("  aviso: " + a);
        if (Avisos.Count > 40) sb.AppendLine($"  ... mais {Avisos.Count - 40} avisos");
        return sb.ToString();
    }
}

/// <summary>Coleta avisos/erros de transações; opcionalmente desfaz a transação quando há erros.</summary>
internal sealed class ColetorFalhas : IFailuresPreprocessor
{
    private readonly bool _desfazerEmErro;
    public List<string> Erros { get; } = new();
    public List<string> Avisos { get; } = new();

    public ColetorFalhas(bool desfazerEmErro) => _desfazerEmErro = desfazerEmErro;

    public FailureProcessingResult PreprocessFailures(FailuresAccessor a)
    {
        var temErro = false;
        var semSolucao = false;
        foreach (var f in a.GetFailureMessages())
        {
            var texto = f.GetDescriptionText();
            if (f.GetSeverity() == FailureSeverity.Warning)
            {
                Avisos.Add(texto);
                a.DeleteWarning(f);
            }
            else
            {
                Erros.Add(texto);
                temErro = true;
                if (!_desfazerEmErro && f.HasResolutions()) a.ResolveFailure(f);
                else semSolucao = true;
            }
        }
        // erro sem solução automática: desfaz em vez de deixar o Revit abrir um diálogo no meio da geração
        if (temErro && (_desfazerEmErro || semSolucao)) return FailureProcessingResult.ProceedWithRollBack;
        return temErro ? FailureProcessingResult.ProceedWithCommit : FailureProcessingResult.Continue;
    }

    /// <summary>Executa <paramref name="acao"/> em uma transação; retorna true se confirmada sem erros.</summary>
    public static bool Executar(Document doc, string nome, bool desfazerEmErro, Action acao, out ColetorFalhas coletor)
    {
        coletor = new ColetorFalhas(desfazerEmErro);
        using var t = new Transaction(doc, "Vetra: " + nome);
        var op = t.GetFailureHandlingOptions();
        op.SetFailuresPreprocessor(coletor);
        op.SetClearAfterRollback(true);
        t.SetFailureHandlingOptions(op);
        t.Start();
        try
        {
            acao();
        }
        catch (Exception ex)
        {
            if (t.HasStarted() && !t.HasEnded()) t.RollBack();
            coletor.Erros.Add(ex.Message);
            return false;
        }
        var status = t.Commit();
        return status == TransactionStatus.Committed && (!desfazerEmErro || coletor.Erros.Count == 0);
    }
}

/// <summary>Opções de carregamento que sobrescrevem a família existente no projeto.</summary>
internal sealed class SobrescreverFamilia : IFamilyLoadOptions
{
    public bool OnFamilyFound(bool familyInUse, out bool overwriteParameterValues)
    {
        overwriteParameterValues = true;
        return true;
    }

    public bool OnSharedFamilyFound(Family sharedFamily, bool familyInUse, out FamilySource source, out bool overwriteParameterValues)
    {
        source = FamilySource.Family;
        overwriteParameterValues = true;
        return true;
    }
}

internal static class Texto
{
    public static string SemAcentos(string s)
    {
        var n = s.Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder();
        foreach (var c in n)
            if (System.Globalization.CharUnicodeInfo.GetUnicodeCategory(c) != System.Globalization.UnicodeCategory.NonSpacingMark) sb.Append(c);
        return sb.ToString().Normalize(NormalizationForm.FormC);
    }

    public static string NomeArquivo(string s)
    {
        var invalidos = System.IO.Path.GetInvalidFileNameChars();
        var r = new string(s.Select(c => invalidos.Contains(c) ? '_' : c).ToArray()).Trim();
        return r.Length == 0 ? "Familia Vetra" : r;
    }
}
