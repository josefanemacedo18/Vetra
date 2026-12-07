using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Windows;
using System.Windows.Interop;
using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using Vetra.Core.Catalogo;
using Vetra.Core.Especificacao;
using Vetra.Core.Modelo;
using Vetra.Revit.Motor;
using Vetra.Revit.UI;

namespace Vetra.Revit.Comandos;

internal static class Execucao
{
    public static void Dono(Window w, UIApplication app) => new WindowInteropHelper(w) { Owner = app.MainWindowHandle };

    /// <summary>Gera as especificações, carrega no projeto (se pedido) e mostra o relatório.</summary>
    public static void Gerar(UIApplication app, IReadOnlyList<EspecificacaoFamilia> specs, string pasta, bool carregar)
    {
        var cfg = ConfiguracaoVetra.Carregar();
        var gerador = new GeradorFamilia(app.Application, cfg);
        var projeto = app.ActiveUIDocument?.Document;
        var podeCarregar = carregar && projeto != null && !projeto.IsFamilyDocument && !projeto.IsReadOnly;
        var registros = new List<RegistroGeracao>();
        var carregadas = new List<Family>();
        JanelaProgresso? progresso = null;
        if (specs.Count > 1)
        {
            progresso = new JanelaProgresso(specs.Count);
            Dono(progresso, app);
            progresso.Show();
        }
        try
        {
            for (var i = 0; i < specs.Count; i++)
            {
                if (progresso?.Cancelado == true) break;
                progresso?.Atualizar(i, $"({i + 1}/{specs.Count}) {specs[i].NomeFamilia ?? specs[i].ReceitaId}");
                var log = gerador.Gerar(specs[i], pasta);
                if (podeCarregar && log.Arquivo != null)
                {
                    var familia = GeradorFamilia.Carregar(projeto!, log.Arquivo, log);
                    if (familia != null) carregadas.Add(familia);
                    // vãos de parede cortina: já cria os tipos de parede que usam o painel
                    if (familia != null && TiposVao.EhVaoCortina(specs[i].Aplicar()))
                    {
                        var avisos = new List<string>();
                        List<Autodesk.Revit.DB.WallType> tipos = new();
                        ColetorFalhas.Executar(projeto!, "tipos de vão", false, () => tipos = TiposVao.Criar(projeto!, familia, avisos.Add), out _);
                        foreach (var t in tipos) log.Info($"Tipo de parede cortina pronto: {t.Name} (desenhe com a ferramenta Parede).");
                        foreach (var a in avisos) log.Aviso(a);
                    }
                }
                registros.Add(log);
            }
        }
        finally
        {
            progresso?.Close();
        }
        var rel = GeradorFamilia.Relatorio(registros);
        try
        {
            Directory.CreateDirectory(pasta);
            File.WriteAllText(Path.Combine(pasta, $"Vetra - relatório {DateTime.Now:yyyyMMdd-HHmmss}.txt"), rel);
        }
        catch { /* relatório em arquivo é opcional */ }
        // uma família gerada sem erros: vai direto para a colocação no projeto (o relatório fica salvo na pasta)
        var unica = specs.Count == 1 && carregadas.Count == 1 && registros.All(r => r.Sucesso) ? carregadas[0] : null;
        if (unica != null && cfg.PosicionarAoGerar && Posicionavel(unica, specs[0]) && app.ActiveUIDocument is { } uidoc)
        {
            var simbolo = unica.GetFamilySymbolIds().Select(projeto!.GetElement).OfType<FamilySymbol>().FirstOrDefault();
            if (simbolo != null)
            {
                try
                {
                    uidoc.PromptForFamilyInstancePlacement(simbolo);
                    return;
                }
                catch (Autodesk.Revit.Exceptions.OperationCanceledException)
                {
                    return; // Esc: o usuário terminou de colocar
                }
                catch (Exception ex)
                {
                    rel += Environment.NewLine + "Colocação automática indisponível: " + ex.Message;
                }
            }
        }
        var janela = new JanelaRelatorio("Vetra — resultado da geração", rel, pasta);
        Dono(janela, app);
        janela.ShowDialog();
    }

    /// <summary>Famílias que se colocam com um clique (painéis e esquadrias de parede cortina entram pela parede cortina).</summary>
    private static bool Posicionavel(Family f, EspecificacaoFamilia spec)
    {
        ModeloFamilia modelo;
        try { modelo = spec.Aplicar().Modelo; }
        catch { return false; }
        var c = f.FamilyCategory?.BuiltInCategory;
        return modelo is ModeloFamilia.Porta or ModeloFamilia.Janela or ModeloFamilia.BaseadaEmFace or ModeloFamilia.BaseadaEmParede
            && c is BuiltInCategory.OST_Doors or BuiltInCategory.OST_Windows or BuiltInCategory.OST_GenericModel;
    }

    public static Element? Selecionado(UIDocument uidoc)
    {
        var ids = uidoc.Selection.GetElementIds();
        return ids.Select(id => uidoc.Document.GetElement(id)).FirstOrDefault(e => e is FamilyInstance || e is FamilySymbol);
    }

    public static Result Erro(string titulo, Exception ex, ref string message)
    {
        message = ex.Message;
        TaskDialog.Show("Vetra — " + titulo, ex.Message);
        return Result.Failed;
    }
}

/// <summary>Base dos comandos que abrem o gerador filtrado por categoria.</summary>
public abstract class CmdGeradorBase : IExternalCommand
{
    protected abstract CategoriaVetra? Filtro { get; }

    public Result Execute(ExternalCommandData data, ref string message, ElementSet elements)
    {
        try
        {
            var cfg = ConfiguracaoVetra.Carregar();
            var janela = new JanelaGerador(cfg, Filtro);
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
            return Execucao.Erro("Gerar", ex, ref message);
        }
    }
}

[Transaction(TransactionMode.Manual)]
public sealed class CmdPorta : CmdGeradorBase { protected override CategoriaVetra? Filtro => CategoriaVetra.Porta; }

[Transaction(TransactionMode.Manual)]
public sealed class CmdJanela : CmdGeradorBase { protected override CategoriaVetra? Filtro => CategoriaVetra.Janela; }

[Transaction(TransactionMode.Manual)]
public sealed class CmdClaraboia : CmdGeradorBase { protected override CategoriaVetra? Filtro => CategoriaVetra.Claraboia; }

[Transaction(TransactionMode.Manual)]
public sealed class CmdCortina : CmdGeradorBase { protected override CategoriaVetra? Filtro => CategoriaVetra.Cortina; }

[Transaction(TransactionMode.Manual)]
public sealed class CmdBiblioteca : CmdGeradorBase { protected override CategoriaVetra? Filtro => null; }

[Transaction(TransactionMode.Manual)]
public sealed class CmdCatalogoCompleto : IExternalCommand
{
    public Result Execute(ExternalCommandData data, ref string message, ElementSet elements)
    {
        try
        {
            var cfg = ConfiguracaoVetra.Carregar();
            var td = new TaskDialog("Vetra — gerar catálogo completo")
            {
                MainInstruction = $"Gerar as {CatalogoVetra.Itens.Count} famílias do catálogo?",
                MainContent = $"Os arquivos .rfa serão salvos em:\n{cfg.PastaSaida}\n\nA geração completa pode levar vários minutos.",
            };
            td.AddCommandLink(TaskDialogCommandLinkId.CommandLink1, "Somente gerar os arquivos");
            td.AddCommandLink(TaskDialogCommandLinkId.CommandLink2, "Gerar e carregar no projeto atual");
            td.CommonButtons = TaskDialogCommonButtons.Cancel;
            var r = td.Show();
            if (r is not (TaskDialogResult.CommandLink1 or TaskDialogResult.CommandLink2)) return Result.Cancelled;
            var specs = CatalogoVetra.Itens.Select(i => new EspecificacaoFamilia { ReceitaId = i.Id, NomeFamilia = i.Nome }).ToList();
            Execucao.Gerar(data.Application, specs, cfg.PastaSaida, r == TaskDialogResult.CommandLink2);
            return Result.Succeeded;
        }
        catch (Exception ex)
        {
            return Execucao.Erro("Catálogo", ex, ref message);
        }
    }
}

[Transaction(TransactionMode.Manual)]
public sealed class CmdDeArquivo : IExternalCommand
{
    public Result Execute(ExternalCommandData data, ref string message, ElementSet elements)
    {
        try
        {
            var dlg = new Microsoft.Win32.OpenFileDialog { Filter = "Especificação Vetra (*.json)|*.json", Multiselect = true, Title = "Especificações Vetra" };
            if (dlg.ShowDialog() != true) return Result.Cancelled;
            var specs = new List<EspecificacaoFamilia>();
            foreach (var arq in dlg.FileNames)
            {
                var json = File.ReadAllText(arq).Trim();
                if (json.StartsWith('['))
                    specs.AddRange(JsonSerializer.Deserialize<List<JsonElement>>(json)!.Select(e => EspecificacaoFamilia.DeJson(e.GetRawText())));
                else specs.Add(EspecificacaoFamilia.DeJson(json));
            }
            var cfg = ConfiguracaoVetra.Carregar();
            Execucao.Gerar(data.Application, specs, cfg.PastaSaida, cfg.CarregarNoProjeto);
            return Result.Succeeded;
        }
        catch (Exception ex)
        {
            return Execucao.Erro("Arquivo", ex, ref message);
        }
    }
}

[Transaction(TransactionMode.Manual)]
public sealed class CmdEditar : IExternalCommand
{
    public Result Execute(ExternalCommandData data, ref string message, ElementSet elements)
    {
        try
        {
            var uidoc = data.Application.ActiveUIDocument;
            var el = uidoc == null ? null : Execucao.Selecionado(uidoc);
            if (el == null)
            {
                TaskDialog.Show("Vetra", "Selecione no projeto uma porta, janela ou claraboia gerada pelo Vetra e execute o comando novamente.");
                return Result.Cancelled;
            }
            var json = InspecaoProjeto.LerEspecificacao(el);
            if (string.IsNullOrEmpty(json))
            {
                TaskDialog.Show("Vetra", "O elemento selecionado não foi gerado pelo Vetra (parâmetro Vetra_Especificacao ausente).");
                return Result.Cancelled;
            }
            var spec = EspecificacaoFamilia.DeJson(json!);
            var familia = el is FamilyInstance fi ? fi.Symbol.Family : ((FamilySymbol)el).Family;
            spec.NomeFamilia = familia.Name;
            var cfg = ConfiguracaoVetra.Carregar();
            if (spec.Grade != null)
            {
                // esquadria personalizada: reabre o criador
                spec.Grade.Nome = familia.Name;
                var criador = new JanelaCriador(cfg, spec.Grade) { Title = $"Vetra — editar {familia.Name}" };
                Execucao.Dono(criador, data.Application);
                if (criador.ShowDialog() != true || criador.Resultado == null) return Result.Cancelled;
                criador.Resultado.NomeFamilia = familia.Name;
                if (criador.Resultado.Grade != null) criador.Resultado.Grade.Nome = familia.Name;
                Execucao.Gerar(data.Application, new[] { criador.Resultado }, criador.PastaSaida, carregar: true);
                return Result.Succeeded;
            }
            var janela = new JanelaGerador(cfg, null, spec, permitirTrocarModelo: false) { Title = $"Vetra — editar {familia.Name}" };
            Execucao.Dono(janela, data.Application);
            if (janela.ShowDialog() != true || janela.Resultado == null) return Result.Cancelled;
            janela.Resultado.NomeFamilia = familia.Name;
            Execucao.Gerar(data.Application, new[] { janela.Resultado }, janela.PastaSaida, carregar: true);
            return Result.Succeeded;
        }
        catch (Exception ex)
        {
            return Execucao.Erro("Editar", ex, ref message);
        }
    }
}

[Transaction(TransactionMode.Manual)]
public sealed class CmdValidar : IExternalCommand
{
    public Result Execute(ExternalCommandData data, ref string message, ElementSet elements)
    {
        try
        {
            var uidoc = data.Application.ActiveUIDocument;
            var el = uidoc == null ? null : Execucao.Selecionado(uidoc);
            if (el == null)
            {
                TaskDialog.Show("Vetra", "Selecione uma família no projeto (porta, janela, claraboia ou painel).");
                return Result.Cancelled;
            }
            var familia = el is FamilyInstance fi ? fi.Symbol.Family : ((FamilySymbol)el).Family;
            var log = InspecaoProjeto.Validar(uidoc!.Document, familia);
            var janela = new JanelaRelatorio("Vetra — validação", log.Resumo() + "\n" + string.Join("\n", log.Mensagens), null);
            Execucao.Dono(janela, data.Application);
            janela.ShowDialog();
            return Result.Succeeded;
        }
        catch (Exception ex)
        {
            return Execucao.Erro("Validar", ex, ref message);
        }
    }
}

[Transaction(TransactionMode.ReadOnly)]
public sealed class CmdRelatorio : IExternalCommand
{
    public Result Execute(ExternalCommandData data, ref string message, ElementSet elements)
    {
        try
        {
            var doc = data.Application.ActiveUIDocument?.Document;
            if (doc == null) return Result.Cancelled;
            var csv = InspecaoProjeto.RelatorioCsv(doc);
            var cfg = ConfiguracaoVetra.Carregar();
            var pasta = cfg.PastaSaida;
            Directory.CreateDirectory(pasta);
            var arq = Path.Combine(pasta, $"Vetra - tipos do projeto {DateTime.Now:yyyyMMdd-HHmmss}.csv");
            File.WriteAllText(arq, csv, new System.Text.UTF8Encoding(true));
            var janela = new JanelaRelatorio("Vetra — famílias e tipos do projeto", $"Salvo em: {arq}\n\n{csv}", pasta);
            Execucao.Dono(janela, data.Application);
            janela.ShowDialog();
            return Result.Succeeded;
        }
        catch (Exception ex)
        {
            return Execucao.Erro("Relatório", ex, ref message);
        }
    }
}

[Transaction(TransactionMode.ReadOnly)]
public sealed class CmdConfigurar : IExternalCommand
{
    public Result Execute(ExternalCommandData data, ref string message, ElementSet elements)
    {
        var cfg = ConfiguracaoVetra.Carregar();
        if (string.IsNullOrWhiteSpace(cfg.PastaTemplates)) cfg.PastaTemplates = data.Application.Application.FamilyTemplatePath;
        var janela = new JanelaConfiguracao(cfg);
        Execucao.Dono(janela, data.Application);
        return janela.ShowDialog() == true ? Result.Succeeded : Result.Cancelled;
    }
}

[Transaction(TransactionMode.ReadOnly)]
public sealed class CmdSobre : IExternalCommand
{
    public Result Execute(ExternalCommandData data, ref string message, ElementSet elements)
    {
        var porCat = CatalogoVetra.Itens.GroupBy(i => i.Categoria).Select(g => $"{CatalogoVetra.NomeCategoria(g.Key)}: {g.Count()} modelos");
        TaskDialog.Show("Vetra",
            $"Vetra {CatalogoVetra.Versao} — gerador de esquadrias paramétricas para Revit 2027.\n\n" +
            string.Join("\n", porCat) +
            $"\n\nConfiguração: {ConfiguracaoVetra.Arquivo}");
        return Result.Succeeded;
    }
}
