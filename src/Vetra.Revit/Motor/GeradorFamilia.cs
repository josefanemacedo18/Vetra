using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using Autodesk.Revit.ApplicationServices;
using Autodesk.Revit.DB;
using Vetra.Core.Construcao;
using Vetra.Core.Especificacao;
using Vetra.Core.Modelo;
using Vetra.Core.Validacao;

namespace Vetra.Revit.Motor;

/// <summary>Gera arquivos .rfa a partir de especificações e, opcionalmente, carrega no projeto.</summary>
public sealed class GeradorFamilia
{
    private readonly Application _app;
    private readonly ConfiguracaoVetra _cfg;

    public GeradorFamilia(Application app, ConfiguracaoVetra cfg)
    {
        _app = app;
        _cfg = cfg;
    }

    public RegistroGeracao Gerar(EspecificacaoFamilia spec, string pastaSaida)
    {
        var relogio = Stopwatch.StartNew();
        var log = new RegistroGeracao { Familia = spec.NomeFamilia ?? spec.ReceitaId };
        Document? fam = null;
        try
        {
            var etapa = Stopwatch.StartNew();
            void Etapa(string nome)
            {
                log.Etapas.Add((nome, etapa.Elapsed));
                etapa.Restart();
            }

            var (receita, erros) = spec.AplicarEValidar();
            log.Familia = receita.Nome;
            if (erros.Count > 0)
            {
                foreach (var e in erros) log.Erro(e);
                return log;
            }
            if (!_cfg.FamiliaCompleta)
            {
                // parâmetros construtivos viram constantes e opções desligadas não geram geometria
                var simples = Simplificador.Simplificar(receita, new OpcoesSimplificacao
                {
                    Manter = new HashSet<string>(spec.Editaveis ?? new List<string>(), StringComparer.Ordinal),
                    DadosCompletos = _cfg.DadosCompletos,
                });
                var errosS = ValidadorReceita.Validar(simples);
                if (errosS.Count == 0)
                {
                    log.Info($"Família simplificada: {simples.Parametros.Count} parâmetros (de {receita.Parametros.Count}), " +
                             $"{simples.Formas.Count} formas (de {receita.Formas.Count}), {simples.Planos.Count} planos (de {receita.Planos.Count}).");
                    receita = simples;
                }
                else log.Aviso("Simplificação recusada pela validação; gerando a família completa: " + errosS[0]);
            }
            if (receita.Modelo is ModeloFamilia.PainelCortina or ModeloFamilia.PortaCortina)
            {
                // painéis de parede cortina: geometria medida a partir da borda esquerda (que o Revit move com a grade)
                var ancorada = Vetra.Core.Catalogo.Cortina.AncorarNaBorda(receita);
                var errosA = ValidadorReceita.Validar(ancorada);
                if (errosA.Count == 0) receita = ancorada;
                else log.Aviso("Ancoragem na borda do painel recusada pela validação: " + errosA[0]);
            }
            Etapa("receita");

            // cache: mesma especificação, versão e opções de geração = o arquivo já gerado serve
            var destino = Path.Combine(pastaSaida, Texto.NomeArquivo(receita.Nome) + ".rfa");
            var chave = ChaveCache(spec);
            if (_cfg.UsarCache && ArquivoEmCache(destino, chave))
            {
                log.Arquivo = destino;
                log.DoCache = true;
                log.Info("Família sem mudanças desde a última geração: arquivo reaproveitado (instantâneo).");
                return log;
            }
            var template = ResolvedorTemplate.Resolver(_cfg, _app.FamilyTemplatePath, receita.Modelo);
            log.Info($"Template: {template}");
            fam = _app.NewFamilyDocument(template) ?? throw new InvalidOperationException("O Revit não criou o documento de família.");

            using var compart = CriarCompartilhados(log);
            var ctx = new ContextoFamilia(fam, receita, log, _cfg, compart);
            ctx.Preparar();
            Etapa("template");
            ctx.CriarParametros();
            Etapa("parâmetros");
            ctx.CriarPlanos();
            Etapa("planos");
            ctx.CriarFormas();
            Etapa("formas");
            ctx.CriarSimbolos();
            ctx.CriarTipos();
            ctx.GravarEspecificacao(spec.ParaJson());
            Etapa("símbolos e tipos");
            if (_cfg.TestarTipos)
            {
                ctx.TestarTipos();
                Etapa("teste dos tipos");
            }

            Directory.CreateDirectory(pastaSaida);
            var caminho = Path.Combine(pastaSaida, Texto.NomeArquivo(receita.Nome) + ".rfa");
            fam.SaveAs(caminho, new SaveAsOptions { OverwriteExistingFile = true, MaximumBackups = 1 });
            Etapa("gravação");
            if (log.Erros.Count == 0) GravarCache(caminho, chave);
            log.Arquivo = caminho;
            ApagarBackups(caminho);
        }
        catch (Exception ex)
        {
            log.Erro(ex.Message);
        }
        finally
        {
            try { fam?.Close(false); } catch { /* documento já fechado */ }
            log.Duracao = relogio.Elapsed;
        }
        return log;
    }

    /// <summary>Impressão digital do que define o arquivo: especificação, versão do Vetra e opções de geração.</summary>
    private string ChaveCache(EspecificacaoFamilia spec)
    {
        var texto = string.Join("|", spec.ParaJson(), Vetra.Core.Catalogo.CatalogoVetra.Versao, _cfg.FamiliaCompleta, _cfg.DadosCompletos,
            _cfg.Idioma, _cfg.Prefixo, _cfg.ParametrosCompartilhados, _cfg.TestarTipos);
        using var sha = System.Security.Cryptography.SHA256.Create();
        return Convert.ToHexString(sha.ComputeHash(Encoding.UTF8.GetBytes(texto)));
    }

    private static string ArquivoCache(string rfa) => rfa + ".vetra";

    private static bool ArquivoEmCache(string rfa, string chave)
    {
        try
        {
            return File.Exists(rfa) && File.Exists(ArquivoCache(rfa)) && File.ReadAllText(ArquivoCache(rfa)).Trim() == chave
                   && File.GetLastWriteTimeUtc(ArquivoCache(rfa)) >= File.GetLastWriteTimeUtc(rfa).AddSeconds(-5);
        }
        catch
        {
            return false;
        }
    }

    private static void GravarCache(string rfa, string chave)
    {
        try { File.WriteAllText(ArquivoCache(rfa), chave); }
        catch { /* cache é opcional */ }
    }

    private ParametrosCompartilhados? CriarCompartilhados(RegistroGeracao log)
    {
        if (!_cfg.ParametrosCompartilhados) return null;
        try
        {
            return new ParametrosCompartilhados(_app);
        }
        catch (Exception ex)
        {
            log.Aviso("Parâmetros compartilhados indisponíveis; usando parâmetros de família: " + ex.Message);
            return null;
        }
    }

    private static void ApagarBackups(string caminho)
    {
        try
        {
            var pasta = Path.GetDirectoryName(caminho)!;
            var nome = Path.GetFileNameWithoutExtension(caminho);
            foreach (var b in Directory.GetFiles(pasta, nome + ".0*.rfa")) File.Delete(b);
        }
        catch { /* backups são opcionais */ }
    }

    /// <summary>Carrega (ou recarrega, sobrescrevendo) o arquivo no projeto.</summary>
    public static Family? Carregar(Document projeto, string caminho, RegistroGeracao log)
    {
        Family? familia = null;
        using var t = new Transaction(projeto, "Vetra: carregar família");
        t.Start();
        try
        {
            if (!projeto.LoadFamily(caminho, new SobrescreverFamilia(), out familia))
            {
                // LoadFamily retorna false quando a família já está idêntica no projeto
                familia = new FilteredElementCollector(projeto).OfClass(typeof(Family)).Cast<Family>()
                    .FirstOrDefault(f => f.Name == Path.GetFileNameWithoutExtension(caminho));
            }
            if (familia != null)
                foreach (var id in familia.GetFamilySymbolIds())
                    if (projeto.GetElement(id) is FamilySymbol fs && !fs.IsActive) fs.Activate();
            t.Commit();
            log.Info("Carregada no projeto.");
        }
        catch (Exception ex)
        {
            t.RollBack();
            log.Aviso("Não foi possível carregar no projeto: " + ex.Message);
        }
        return familia;
    }

    public static string Relatorio(IEnumerable<RegistroGeracao> registros)
    {
        var lista = registros.ToList();
        var sb = new StringBuilder();
        sb.AppendLine($"Vetra — {lista.Count(r => r.Sucesso)} de {lista.Count} famílias geradas sem erros.");
        sb.AppendLine();
        foreach (var r in lista) sb.AppendLine(r.Resumo());
        return sb.ToString();
    }
}

/// <summary>Leitura de famílias Vetra já carregadas no projeto.</summary>
public static class InspecaoProjeto
{
    public static string? LerEspecificacao(Element el)
    {
        var simbolo = el switch
        {
            FamilyInstance fi => fi.Symbol,
            FamilySymbol fs => fs,
            _ => null,
        };
        return simbolo?.LookupParameter("Vetra_Especificacao")?.AsString();
    }

    public static IEnumerable<FamilySymbol> SimbolosVetra(Document doc) =>
        new FilteredElementCollector(doc).OfClass(typeof(FamilySymbol)).Cast<FamilySymbol>()
            .Where(s => !string.IsNullOrEmpty(s.LookupParameter("Vetra_Receita")?.AsString()));

    /// <summary>CSV com todos os tipos Vetra do projeto e suas dimensões principais.</summary>
    public static string RelatorioCsv(Document doc)
    {
        var sb = new StringBuilder();
        sb.AppendLine("Familia;Tipo;Receita;Categoria;Largura (mm);Altura/Comprimento (mm);Instancias");
        var contagem = new FilteredElementCollector(doc).OfClass(typeof(FamilyInstance)).Cast<FamilyInstance>()
            .GroupBy(i => i.Symbol.Id).ToDictionary(g => g.Key, g => g.Count());
        foreach (var s in SimbolosVetra(doc).OrderBy(s => s.FamilyName).ThenBy(s => s.Name))
        {
            double Dim(params string[] nomes)
            {
                foreach (var n in nomes)
                {
                    var p = s.LookupParameter(n);
                    if (p is { StorageType: StorageType.Double }) return Unidades.ParaMm(p.AsDouble());
                }
                return 0;
            }
            sb.AppendLine(string.Join(";",
                s.FamilyName, s.Name, s.LookupParameter("Vetra_Receita")?.AsString(), s.Category?.Name,
                Dim("Largura", "Width").ToString("0"), Dim("Altura", "Height", "Comprimento").ToString("0"),
                contagem.TryGetValue(s.Id, out var n) ? n : 0));
        }
        return sb.ToString();
    }

    /// <summary>Abre a família selecionada, testa todos os tipos e devolve o relatório (sem salvar).</summary>
    public static RegistroGeracao Validar(Document projeto, Family familia)
    {
        var log = new RegistroGeracao { Familia = familia.Name };
        var relogio = Stopwatch.StartNew();
        Document? fam = null;
        try
        {
            fam = projeto.EditFamily(familia);
            var json = fam.FamilyManager.get_Parameter("Vetra_Especificacao") is { } fp && fam.FamilyManager.CurrentType != null
                ? fam.FamilyManager.CurrentType.AsString(fp)
                : null;
            if (!string.IsNullOrEmpty(json))
            {
                var (_, erros) = EspecificacaoFamilia.DeJson(json!).AplicarEValidar();
                foreach (var e in erros) log.Aviso("Especificação: " + e);
            }
            else log.Aviso("Família sem especificação Vetra (não foi gerada pelo Vetra ou foi editada manualmente).");
            log.Tipos = fam.FamilyManager.Types.Size;
            var atual = fam.FamilyManager.CurrentType?.Name;
            foreach (var t in fam.FamilyManager.Types.Cast<FamilyType>().ToList())
            {
                var ok = ColetorFalhas.Executar(fam, "teste " + t.Name, true, () =>
                {
                    fam.FamilyManager.CurrentType = t;
                    fam.Regenerate();
                }, out var c);
                if (!ok)
                {
                    log.TiposComFalha++;
                    log.Aviso($"Tipo '{t.Name}': {string.Join("; ", c.Erros.Distinct())}");
                }
            }
            _ = atual;
            log.Info($"{log.Tipos - log.TiposComFalha} de {log.Tipos} tipos flexionaram corretamente.");
            log.Arquivo = familia.Name;
        }
        catch (Exception ex)
        {
            log.Erro(ex.Message);
        }
        finally
        {
            try { fam?.Close(false); } catch { /* ignorado */ }
            log.Duracao = relogio.Elapsed;
        }
        return log;
    }
}
