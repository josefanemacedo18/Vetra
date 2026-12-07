using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using Vetra.Core.Modelo;
using Vetra.Revit.Motor;

namespace Vetra.Revit;

/// <summary>Configurações do Vetra gravadas em %AppData%\Vetra\config.json.</summary>
public sealed class ConfiguracaoVetra
{

    public string PastaTemplates { get; set; } = "";
    public string PastaSaida { get; set; } = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "Vetra", "Familias");
    public bool CarregarNoProjeto { get; set; } = true;
    /// <summary>Testa cada tipo depois de gerar (mais lento; útil para depurar famílias).</summary>
    public bool TestarTipos { get; set; }
    /// <summary>
    /// Gera a família com todos os parâmetros construtivos editáveis (espessuras, perfis, ferragens...). Desligado (padrão),
    /// a família tem só os parâmetros essenciais e é gerada muito mais rápido.
    /// </summary>
    public bool FamiliaCompleta { get; set; }
    /// <summary>Mantém todos os dados BIM (URL, código do fabricante, fator solar...).</summary>
    public bool DadosCompletos { get; set; }
    /// <summary>Reaproveita o .rfa quando a especificação não mudou desde a última geração.</summary>
    public bool UsarCache { get; set; } = true;
    /// <summary>Depois de gerar uma única família, já inicia a colocação no projeto.</summary>
    public bool PosicionarAoGerar { get; set; } = true;
    /// <summary>Versão do arquivo de configuração (para migrar padrões antigos).</summary>
    public int VersaoConfig { get; set; }
    /// <summary>Arquivo .rft escolhido manualmente para cada modelo (sobrepõe a busca automática).</summary>
    public Dictionary<string, string> Templates { get; set; } = new();
    /// <summary>Idioma dos nomes de parâmetros criados nas famílias.</summary>
    public Vetra.Core.IdiomaParametros Idioma { get; set; } = Vetra.Core.IdiomaParametros.Portugues;
    /// <summary>Prefixo opcional dos parâmetros (ex.: "VT_").</summary>
    public string Prefixo { get; set; } = "";
    /// <summary>Cria dados, materiais e identificação como parâmetros compartilhados (aparecem em tabelas e etiquetas).</summary>
    public bool ParametrosCompartilhados { get; set; } = true;
    /// <summary>Unidade de comprimento exibida na interface: mm, cm, m ou pol.</summary>
    public string Unidade { get; set; } = "mm";

    public double FatorUnidade => Unidade switch { "cm" => 10, "m" => 1000, "pol" => 25.4, _ => 1 };

    /// <summary>Nome do parâmetro no Revit conforme idioma e prefixo.</summary>
    public string NomeParametro(string nome) => Vetra.Core.Traducao.Nome(nome, Idioma, Prefixo);

    public static string Pasta => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Vetra");
    public static string Arquivo => Path.Combine(Pasta, "config.json");

    public static ConfiguracaoVetra Carregar()
    {
        try
        {
            if (File.Exists(Arquivo))
            {
                var c = JsonSerializer.Deserialize<ConfiguracaoVetra>(File.ReadAllText(Arquivo)) ?? new ConfiguracaoVetra();
                if (c.VersaoConfig < 14)
                {
                    // 1.4: o teste de tipos deixou de ser padrão (geração rápida)
                    c.TestarTipos = false;
                    c.VersaoConfig = 14;
                }
                return c;
            }
        }
        catch
        {
            // configuração corrompida: usa os padrões
        }
        return new ConfiguracaoVetra();
    }

    public void Salvar()
    {
        VersaoConfig = 14;
        Directory.CreateDirectory(Pasta);
        File.WriteAllText(Arquivo, JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true }));
    }
}

/// <summary>Localiza o template .rft de cada modelo (português ou inglês, métrico ou imperial).</summary>
public static class ResolvedorTemplate
{
    private static readonly Dictionary<ModeloFamilia, string[]> Nomes = new()
    {
        [ModeloFamilia.Porta] = new[] { "Metric Door.rft", "M_Door.rft", "Porta métrica.rft", "Porta Métrica.rft", "Door.rft", "Porta.rft" },
        [ModeloFamilia.Janela] = new[] { "Metric Window.rft", "M_Window.rft", "Janela métrica.rft", "Janela Métrica.rft", "Window.rft", "Janela.rft" },
        [ModeloFamilia.BaseadaEmFace] = new[]
        {
            "Metric Generic Model face based.rft", "Generic Model face based.rft", "Modelo genérico métrico baseado em face.rft",
            "Modelo genérico baseado em face.rft",
        },
        [ModeloFamilia.PainelCortina] = new[] { "Metric Curtain Wall Panel.rft", "Curtain Wall Panel.rft", "Painel de parede cortina métrico.rft" },
        [ModeloFamilia.PortaCortina] = new[] { "Metric Door - Curtain Wall.rft", "Door - Curtain Wall.rft", "Porta métrica - Parede cortina.rft" },
        [ModeloFamilia.BaseadaEmParede] = new[]
        {
            "Metric Generic Model wall based.rft", "Generic Model wall based.rft", "Modelo genérico métrico baseado em parede.rft",
            "Modelo genérico baseado em parede.rft",
        },
    };

    public static string Resolver(ConfiguracaoVetra cfg, string pastaPadrao, ModeloFamilia modelo)
    {
        if (cfg.Templates.TryGetValue(modelo.ToString(), out var manual) && File.Exists(manual)) return manual;

        var pastas = new List<string>();
        if (!string.IsNullOrWhiteSpace(cfg.PastaTemplates) && Directory.Exists(cfg.PastaTemplates)) pastas.Add(cfg.PastaTemplates);
        if (!string.IsNullOrWhiteSpace(pastaPadrao) && Directory.Exists(pastaPadrao))
        {
            pastas.Add(pastaPadrao);
            var pai = Directory.GetParent(pastaPadrao)?.FullName;
            if (pai != null) pastas.Add(pai);
        }
        var programData = Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData);
        var padraoAutodesk = Path.Combine(programData, "Autodesk", "RVT 2027", "Family Templates");
        if (Directory.Exists(padraoAutodesk)) pastas.Add(padraoAutodesk);

        var arquivos = pastas.Distinct(StringComparer.OrdinalIgnoreCase)
            .SelectMany(p =>
            {
                try { return Directory.EnumerateFiles(p, "*.rft", SearchOption.AllDirectories); }
                catch { return Enumerable.Empty<string>(); }
            })
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        foreach (var nome in Nomes[modelo])
        {
            var achado = arquivos.FirstOrDefault(a => string.Equals(Path.GetFileName(a), nome, StringComparison.OrdinalIgnoreCase));
            if (achado != null) return achado;
        }

        // busca aproximada por palavras-chave
        bool Contem(string a, params string[] chaves) => chaves.Any(c => a.Contains(c));
        var candidatos = arquivos.Select(a => (Caminho: a, Nome: Texto.SemAcentos(Path.GetFileNameWithoutExtension(a)).ToLowerInvariant()))
            .Where(a => modelo switch
            {
                ModeloFamilia.Porta => Contem(a.Nome, "door", "porta") && !Contem(a.Nome, "curtain", "cortina"),
                ModeloFamilia.Janela => Contem(a.Nome, "window", "janela") && !Contem(a.Nome, "curtain", "cortina"),
                ModeloFamilia.BaseadaEmFace => Contem(a.Nome, "face based", "baseado em face", "baseada em face") && Contem(a.Nome, "generic", "generico"),
                ModeloFamilia.PainelCortina => Contem(a.Nome, "curtain wall panel", "painel de parede cortina", "painel cortina"),
                ModeloFamilia.PortaCortina => Contem(a.Nome, "door", "porta") && Contem(a.Nome, "curtain", "cortina"),
                ModeloFamilia.BaseadaEmParede => Contem(a.Nome, "wall based", "baseado em parede", "baseada em parede") && Contem(a.Nome, "generic", "generico"),
                _ => false,
            })
            .OrderByDescending(a => Contem(a.Nome, "metric", "metrico", "metrica"))
            .ToList();
        if (candidatos.Count > 0) return candidatos[0].Caminho;

        throw new FileNotFoundException(
            $"Template do modelo '{modelo}' não encontrado em: {string.Join("; ", pastas)}. " +
            "Abra Vetra › Configuração e indique a pasta de templates de família ou o arquivo .rft correspondente.");
    }
}
