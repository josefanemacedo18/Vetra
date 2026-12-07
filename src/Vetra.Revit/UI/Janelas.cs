using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using Vetra.Core.Modelo;

namespace Vetra.Revit.UI;

/// <summary>Exibe um relatório de texto com opção de copiar e abrir a pasta das famílias.</summary>
public sealed class JanelaRelatorio : JanelaVetra
{
    public JanelaRelatorio(string titulo, string texto, string? pasta)
    {
        Title = titulo;
        Width = 900;
        Height = 620;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        var caixa = new TextBox
        {
            Text = texto, IsReadOnly = true, FontFamily = new FontFamily("Consolas"), FontSize = 12,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalScrollBarVisibility = ScrollBarVisibility.Auto, TextWrapping = TextWrapping.NoWrap,
        };
        var botoes = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 8, 0, 0) };
        void Add(string t, Action a)
        {
            var b = new Button { Content = t, Padding = new Thickness(12, 4, 12, 4), Margin = new Thickness(4, 0, 0, 0) };
            b.Click += (_, _) => a();
            botoes.Children.Add(b);
        }
        Add("Copiar", () => Clipboard.SetText(texto));
        if (pasta != null && Directory.Exists(pasta)) Add("Abrir pasta", () => Process.Start(new ProcessStartInfo("explorer.exe", $"\"{pasta}\"") { UseShellExecute = true }));
        Add("Fechar", Close);
        var p = new DockPanel { Margin = new Thickness(12) };
        DockPanel.SetDock(botoes, Dock.Bottom);
        p.Children.Add(botoes);
        p.Children.Add(caixa);
        Content = p;
    }
}

/// <summary>Janela não modal de progresso para gerações em lote.</summary>
public sealed class JanelaProgresso : JanelaVetra
{
    private readonly ProgressBar _barra = new() { Height = 18, Minimum = 0 };
    private readonly TextBlock _texto = new() { Margin = new Thickness(0, 0, 0, 8), TextWrapping = TextWrapping.Wrap };
    public bool Cancelado { get; private set; }

    public JanelaProgresso(int total)
    {
        Title = "Vetra — gerando famílias";
        Width = 520;
        Height = 170;
        ResizeMode = ResizeMode.NoResize;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        Topmost = true;
        _barra.Maximum = Math.Max(1, total);
        var cancelar = new Button { Content = "Cancelar", Padding = new Thickness(12, 4, 12, 4), Margin = new Thickness(0, 10, 0, 0), HorizontalAlignment = HorizontalAlignment.Right };
        cancelar.Click += (_, _) => { Cancelado = true; _texto.Text = "Cancelando após a família atual..."; };
        var p = new StackPanel { Margin = new Thickness(14) };
        p.Children.Add(_texto);
        p.Children.Add(_barra);
        p.Children.Add(cancelar);
        Content = p;
    }

    public void Atualizar(int feitos, string texto)
    {
        _barra.Value = feitos;
        if (!Cancelado) _texto.Text = texto;
        Dispatcher.Invoke(DispatcherPriority.Background, new Action(() => { }));
    }
}

/// <summary>Configuração de pastas e templates.</summary>
public sealed class JanelaConfiguracao : JanelaVetra
{
    private readonly ConfiguracaoVetra _cfg;
    private readonly TextBox _templates = new() { MinWidth = 420 };
    private readonly TextBox _saida = new() { MinWidth = 420 };
    private readonly CheckBox _carregar = new() { Content = "Carregar no projeto após gerar" };
    private readonly CheckBox _testar = new() { Content = "Testar todos os tipos (flexionar) antes de salvar (mais lento)" };
    private readonly CheckBox _completa = new() { Content = "Família completa: todos os parâmetros construtivos editáveis no Revit (geração mais lenta)" };
    private readonly CheckBox _dados = new() { Content = "Dados BIM completos (URL, código do fabricante, fator solar, usos indicados)" };
    private readonly CheckBox _cache = new() { Content = "Reaproveitar famílias sem mudanças (cache: gerar de novo é instantâneo)" };
    private readonly CheckBox _posicionar = new() { Content = "Depois de gerar uma família, já começar a colocá-la no projeto" };
    private readonly CheckBox _compartilhados = new() { Content = "Criar dados, materiais e identificação como parâmetros compartilhados (para tabelas e etiquetas)" };
    private readonly ComboBox _idioma = new() { Width = 160 };
    private readonly TextBox _prefixo = new() { Width = 100 };
    private readonly ComboBox _unidade = new() { Width = 100 };
    private readonly System.Collections.Generic.Dictionary<ModeloFamilia, TextBox> _arquivos = new();

    public JanelaConfiguracao(ConfiguracaoVetra cfg)
    {
        _cfg = cfg;
        Title = "Vetra — Configuração";
        Width = 760;
        SizeToContent = SizeToContent.Height;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        _templates.Text = cfg.PastaTemplates;
        _saida.Text = cfg.PastaSaida;
        _carregar.IsChecked = cfg.CarregarNoProjeto;
        _testar.IsChecked = cfg.TestarTipos;
        _completa.IsChecked = cfg.FamiliaCompleta;
        _dados.IsChecked = cfg.DadosCompletos;
        _cache.IsChecked = cfg.UsarCache;
        _posicionar.IsChecked = cfg.PosicionarAoGerar;
        _compartilhados.IsChecked = cfg.ParametrosCompartilhados;
        _idioma.Items.Add("Português");
        _idioma.Items.Add("English");
        _idioma.SelectedIndex = cfg.Idioma == Vetra.Core.IdiomaParametros.Ingles ? 1 : 0;
        _prefixo.Text = cfg.Prefixo;
        foreach (var u in new[] { "mm", "cm", "m", "pol" }) _unidade.Items.Add(u);
        _unidade.SelectedItem = cfg.Unidade;
        if (_unidade.SelectedIndex < 0) _unidade.SelectedIndex = 0;

        var p = new StackPanel { Margin = new Thickness(14) };
        p.Children.Add(Linha("Pasta de templates (.rft):", _templates, pasta: true));
        p.Children.Add(Linha("Pasta de saída das famílias:", _saida, pasta: true));
        p.Children.Add(_carregar);
        p.Children.Add(_testar);
        p.Children.Add(_completa);
        p.Children.Add(_dados);
        p.Children.Add(_cache);
        p.Children.Add(_posicionar);
        p.Children.Add(_compartilhados);
        var linha = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 8, 0, 0) };
        linha.Children.Add(new TextBlock { Text = "Nomes dos parâmetros:", VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 6, 0) });
        linha.Children.Add(_idioma);
        linha.Children.Add(new TextBlock { Text = "  Prefixo:", VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 6, 0) });
        linha.Children.Add(_prefixo);
        linha.Children.Add(new TextBlock { Text = "  Unidade na interface:", VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 6, 0) });
        linha.Children.Add(_unidade);
        p.Children.Add(linha);
        p.Children.Add(new TextBlock
        {
            Text = "Templates específicos (opcional — deixe vazio para busca automática em português ou inglês):",
            Margin = new Thickness(0, 12, 0, 4), FontWeight = FontWeights.SemiBold,
        });
        foreach (var m in Enum.GetValues<ModeloFamilia>())
        {
            var t = new TextBox { MinWidth = 420, Text = cfg.Templates.TryGetValue(m.ToString(), out var v) ? v : "" };
            _arquivos[m] = t;
            p.Children.Add(Linha(Nome(m) + ":", t, pasta: false));
        }
        var ok = new Button { Content = "Salvar", IsDefault = true, Padding = new Thickness(16, 4, 16, 4), HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 12, 0, 0) };
        ok.Click += (_, _) => Salvar();
        p.Children.Add(ok);
        Content = p;
    }

    private static string Nome(ModeloFamilia m) => m switch
    {
        ModeloFamilia.Porta => "Porta",
        ModeloFamilia.Janela => "Janela",
        ModeloFamilia.BaseadaEmFace => "Baseada em face (claraboias)",
        ModeloFamilia.PainelCortina => "Painel de parede cortina",
        ModeloFamilia.BaseadaEmParede => "Baseada em parede (nichos, tubulação)",
        _ => "Porta de parede cortina",
    };

    private UIElement Linha(string rotulo, TextBox caixa, bool pasta)
    {
        var g = new Grid { Margin = new Thickness(0, 0, 0, 6) };
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(210) });
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        var t = new TextBlock { Text = rotulo, VerticalAlignment = VerticalAlignment.Center };
        var b = new Button { Content = "...", Width = 32, Margin = new Thickness(4, 0, 0, 0) };
        b.Click += (_, _) =>
        {
            if (pasta)
            {
                var d = new Microsoft.Win32.OpenFolderDialog();
                if (d.ShowDialog(this) == true) caixa.Text = d.FolderName;
            }
            else
            {
                var d = new Microsoft.Win32.OpenFileDialog { Filter = "Template de família (*.rft)|*.rft" };
                if (d.ShowDialog(this) == true) caixa.Text = d.FileName;
            }
        };
        Grid.SetColumn(caixa, 1);
        Grid.SetColumn(b, 2);
        g.Children.Add(t);
        g.Children.Add(caixa);
        g.Children.Add(b);
        return g;
    }

    private void Salvar()
    {
        _cfg.PastaTemplates = _templates.Text.Trim();
        _cfg.PastaSaida = _saida.Text.Trim();
        _cfg.CarregarNoProjeto = _carregar.IsChecked == true;
        _cfg.TestarTipos = _testar.IsChecked == true;
        _cfg.FamiliaCompleta = _completa.IsChecked == true;
        _cfg.DadosCompletos = _dados.IsChecked == true;
        _cfg.UsarCache = _cache.IsChecked == true;
        _cfg.PosicionarAoGerar = _posicionar.IsChecked == true;
        _cfg.ParametrosCompartilhados = _compartilhados.IsChecked == true;
        _cfg.Idioma = _idioma.SelectedIndex == 1 ? Vetra.Core.IdiomaParametros.Ingles : Vetra.Core.IdiomaParametros.Portugues;
        _cfg.Prefixo = new string(_prefixo.Text.Trim().Where(c => char.IsLetterOrDigit(c) || c == '_').ToArray());
        _cfg.Unidade = _unidade.SelectedItem as string ?? "mm";
        _cfg.Templates = _arquivos.Where(kv => kv.Value.Text.Trim().Length > 0).ToDictionary(kv => kv.Key.ToString(), kv => kv.Value.Text.Trim());
        _cfg.Salvar();
        DialogResult = true;
    }
}
