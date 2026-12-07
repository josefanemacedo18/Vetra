using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Vetra.Core.Catalogo;
using Vetra.Core.Modelo;
using Vetra.Core.Visualizacao;

namespace Vetra.Revit.UI;

/// <summary>Escolha dos vãos de parede cortina e das espessuras de parede para criar os tipos.</summary>
public sealed class JanelaVaos : JanelaVetra
{
    private readonly ListBox _lista = new() { SelectionMode = SelectionMode.Extended };
    private readonly Image _previa = new() { Height = 300, Stretch = Stretch.Uniform };
    private readonly TextBlock _descricao = new() { TextWrapping = TextWrapping.Wrap, Foreground = Brushes.DimGray, Margin = new Thickness(0, 6, 0, 8) };
    private readonly Dictionary<double, CheckBox> _espessuras = new();
    private readonly TextBox _outra = new() { Width = 70, ToolTip = "Outra espessura em mm (ex.: 120)" };
    private readonly TextBox _matRequadro = new() { Width = 180, Text = "Reboco" };
    private readonly TextBox _matParede = new() { Width = 180, Text = "Alvenaria" };
    private readonly CheckBox _requadro = new()
    {
        Content = "Com requadro (revestimento das faces do vão). Desmarcado: recorte puro, só a parede aparece.", IsChecked = false, Margin = new Thickness(0, 4, 0, 0),
    };
    private readonly CheckBox _desenhar = new() { Content = "Abrir a ferramenta Parede com o tipo de recorte ao terminar", IsChecked = true, Margin = new Thickness(0, 4, 0, 0) };
    private readonly CheckBox _recorte = new()
    {
        Content = "Criar o tipo de recorte puro \"Vetra Vão - Recorte\" (painel vazio). Para arco, óculo, empena, losango etc.: desenhe com ele e use Formato do vão.",
        IsChecked = true, Margin = new Thickness(0, 0, 0, 8), FontWeight = FontWeights.SemiBold,
    };
    private readonly TextBlock _status = new() { Foreground = Brushes.Firebrick, TextWrapping = TextWrapping.Wrap };

    public List<string> Modelos { get; } = new();
    public List<double> Espessuras { get; } = new();
    public string MaterialRequadro => _matRequadro.Text.Trim();
    public string MaterialParede => _matParede.Text.Trim();
    public bool Requadro => _requadro.IsChecked == true;
    public bool Desenhar => _desenhar.IsChecked == true;
    public bool Recorte => _recorte.IsChecked == true;

    private sealed record Item(Receita Receita)
    {
        public override string ToString() => Motor.TiposVao.NomeCurto(Receita.Nome);
    }

    public JanelaVaos(double? espessuraSelecionada, string? materialParede = null)
    {
        Title = "Vetra — Vãos na parede (parede cortina)";
        Width = 1060;
        Height = 720;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;

        var raiz = new DockPanel { Margin = new Thickness(12) };
        var explicacao = new TextBlock
        {
            TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 10),
            Text = "O Vetra cria tipos de PAREDE CORTINA que se embutem na parede e a recortam, como o tipo \"Abertura\". Nos formatos especiais, " +
                   "o painel só devolve a parede nos cantos (arco, óculo, triângulos), com a espessura e o material da parede. Selecione a parede antes de abrir esta janela. " +
                   "Depois use a ferramenta Parede, escolha o tipo \"Vetra Vão - ...\" e desenhe sobre a parede: o comprimento é a largura do vão, " +
                   "a altura desconectada é a altura e o deslocamento da base é o peitoril. Ajuste depois com as setas ou no perfil.",
        };
        DockPanel.SetDock(explicacao, Dock.Top);
        raiz.Children.Add(explicacao);

        var botoes = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 10, 0, 0) };
        var ok = new Button { Content = "Criar tipos de parede", Padding = new Thickness(14, 4, 14, 4), IsDefault = true, FontWeight = FontWeights.SemiBold };
        ok.Click += (_, _) => Confirmar();
        var cancelar = new Button { Content = "Cancelar", Padding = new Thickness(14, 4, 14, 4), Margin = new Thickness(6, 0, 0, 0), IsCancel = true };
        botoes.Children.Add(ok);
        botoes.Children.Add(cancelar);
        var rodape = new StackPanel();
        rodape.Children.Add(_status);
        rodape.Children.Add(botoes);
        DockPanel.SetDock(rodape, Dock.Bottom);
        raiz.Children.Add(rodape);

        var esq = new DockPanel { Width = 330, Margin = new Thickness(0, 0, 12, 0) };
        var rotulo = new TextBlock { Text = "Painéis de vão retangular (Ctrl para vários; nenhum = só o recorte):", FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 0, 0, 4), TextWrapping = TextWrapping.Wrap };
        DockPanel.SetDock(rotulo, Dock.Top);
        esq.Children.Add(rotulo);
        esq.Children.Add(_lista);
        DockPanel.SetDock(esq, Dock.Left);
        raiz.Children.Add(esq);

        var dir = new StackPanel();
        dir.Children.Add(_recorte);
        dir.Children.Add(new TextBlock { Text = "Painéis para vãos retangulares (opcional):", FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 0, 0, 4) });
        dir.Children.Add(new Border { BorderBrush = Brushes.LightGray, BorderThickness = new Thickness(1), Background = Brushes.White, Child = _previa });
        dir.Children.Add(_descricao);
        dir.Children.Add(new TextBlock { Text = "Espessuras de parede (um tipo para cada):", FontWeight = FontWeights.SemiBold });
        var esp = new WrapPanel { Margin = new Thickness(0, 4, 0, 4) };
        foreach (var e in VaosCortina.Espessuras)
        {
            var cb = new CheckBox { Content = VaosCortina.NomeEspessura(e).Replace("Parede ", ""), IsChecked = e == 150, Margin = new Thickness(0, 0, 14, 0) };
            _espessuras[e] = cb;
            esp.Children.Add(cb);
        }
        esp.Children.Add(new TextBlock { Text = "outra (mm):", VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(6, 0, 4, 0) });
        esp.Children.Add(_outra);
        dir.Children.Add(esp);
        if (!string.IsNullOrWhiteSpace(materialParede)) _matParede.Text = materialParede;
        if (espessuraSelecionada is { } sel && sel > 20)
        {
            var arred = Math.Round(sel);
            if (_espessuras.TryGetValue(arred, out var cb)) cb.IsChecked = true;
            else _outra.Text = arred.ToString(CultureInfo.InvariantCulture);
            dir.Children.Add(new TextBlock
            {
                Text = $"Parede selecionada: {arred:0} mm{(string.IsNullOrWhiteSpace(materialParede) ? "" : $", material \"{materialParede}\"")}. " +
                       "Os cantos devolvidos nos formatos especiais (arcos, óculo, triângulos) usam esse material e essa espessura.",
                Foreground = Brushes.SeaGreen, TextWrapping = TextWrapping.Wrap,
            });
        }
        var mats = new WrapPanel { Margin = new Thickness(0, 8, 0, 0) };
        mats.Children.Add(new TextBlock { Text = "Material do requadro:", VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 4, 0) });
        mats.Children.Add(_matRequadro);
        mats.Children.Add(new TextBlock { Text = "   Material da parede (arcos, fundos):", VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 4, 0) });
        mats.Children.Add(_matParede);
        dir.Children.Add(mats);
        dir.Children.Add(_requadro);
        dir.Children.Add(_desenhar);
        raiz.Children.Add(new ScrollViewer { Content = dir, VerticalScrollBarVisibility = ScrollBarVisibility.Auto });
        Content = raiz;

        foreach (var r in VaosCortina.Todas()) _lista.Items.Add(new Item(r));
        _lista.SelectionChanged += (_, _) => Mostrar();
        _lista.SelectedIndex = -1;
        Mostrar(VaosCortina.Todas().First());
    }

    private void Mostrar()
    {
        if (_lista.SelectedItem is Item it) Mostrar(it.Receita);
    }

    private void Mostrar(Receita r)
    {
        _descricao.Text = r.Descricao;
        try { _previa.Source = PreVisualizacao.Criar(Miniatura.Gerar(r), 700, 300); }
        catch { _previa.Source = null; }
    }

    private void Confirmar()
    {
        Modelos.Clear();
        Espessuras.Clear();
        Modelos.AddRange(_lista.SelectedItems.Cast<Item>().Select(i => i.Receita.Id));
        Espessuras.AddRange(_espessuras.Where(kv => kv.Value.IsChecked == true).Select(kv => kv.Key));
        var outra = _outra.Text.Trim().Replace(',', '.');
        if (outra.Length > 0)
        {
            if (double.TryParse(outra, NumberStyles.Float, CultureInfo.InvariantCulture, out var v) && v is >= 50 and <= 600) Espessuras.Add(Math.Round(v));
            else
            {
                _status.Text = "Espessura inválida: use de 50 a 600 mm.";
                return;
            }
        }
        if (Modelos.Count == 0 && !Recorte) { _status.Text = "Marque o recorte puro ou escolha ao menos um painel de vão."; return; }
        if (Modelos.Count > 0 && Espessuras.Count == 0) { _status.Text = "Escolha ao menos uma espessura de parede."; return; }
        DialogResult = true;
    }
}
