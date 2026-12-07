using System;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using Vetra.Core.Catalogo;

namespace Vetra.Revit.UI;

/// <summary>Escolha do formato do recorte (arco, óculo, empena...) aplicado ao perfil das paredes cortina selecionadas.</summary>
public sealed class JanelaFormatoVao : JanelaVetra
{
    private readonly ListBox _lista = new();
    private readonly Canvas _previa = new() { Width = 420, Height = 420, Background = Brushes.White, ClipToBounds = true };
    private readonly TextBox _flecha = new() { Width = 80 };
    private readonly TextBox _empena = new() { Width = 80 };
    private readonly TextBox _desnivel = new() { Width = 80 };
    private readonly TextBox _raio = new() { Width = 80 };
    private readonly CheckBox _inferiores = new() { Content = "Arredondar também os cantos de baixo", IsChecked = true };
    private readonly CheckBox _direita = new() { Content = "Lado mais alto à direita", IsChecked = true };
    private readonly CheckBox _trocar = new()
    {
        Content = "Se o tipo da parede cortina tiver vidro ou outro painel, trocar para \"Vetra Vão - Recorte\" (painel vazio)", IsChecked = true,
    };
    private readonly TextBlock _status = new() { Foreground = Brushes.Firebrick, TextWrapping = TextWrapping.Wrap };
    private readonly double _largura, _altura;

    public FormatoVao Formato { get; private set; } = FormatoVao.ArcoPleno;
    public OpcoesFormato Opcoes { get; } = new();
    public bool TrocarTipo => _trocar.IsChecked == true;

    public JanelaFormatoVao(int quantidade, double larguraMm, double alturaMm)
    {
        _largura = larguraMm > 0 ? larguraMm : 1000;
        _altura = alturaMm > 0 ? alturaMm : 2100;
        Title = "Vetra — Formato do vão";
        Width = 900;
        Height = 640;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;

        var raiz = new DockPanel { Margin = new Thickness(12) };
        var topo = new TextBlock
        {
            TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 10),
            Text = $"{quantidade} vão(s) selecionado(s){(quantidade == 1 ? $" — {_largura:0} x {_altura:0} mm" : "")}. O contorno da parede cortina embutida " +
                   "recebe o formato e o Revit recorta a parede igual. Mudou o tamanho do vão? Aplique o formato de novo.",
        };
        DockPanel.SetDock(topo, Dock.Top);
        raiz.Children.Add(topo);

        var botoes = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 10, 0, 0) };
        var ok = new Button { Content = "Aplicar formato", Padding = new Thickness(14, 4, 14, 4), IsDefault = true, FontWeight = FontWeights.SemiBold };
        ok.Click += (_, _) => Confirmar();
        botoes.Children.Add(ok);
        botoes.Children.Add(new Button { Content = "Cancelar", Padding = new Thickness(14, 4, 14, 4), Margin = new Thickness(6, 0, 0, 0), IsCancel = true });
        var rodape = new StackPanel();
        rodape.Children.Add(_trocar);
        rodape.Children.Add(_status);
        rodape.Children.Add(botoes);
        DockPanel.SetDock(rodape, Dock.Bottom);
        raiz.Children.Add(rodape);

        DockPanel.SetDock(_lista, Dock.Left);
        _lista.Width = 250;
        _lista.Margin = new Thickness(0, 0, 12, 0);
        raiz.Children.Add(_lista);

        var dir = new StackPanel();
        dir.Children.Add(new Border { BorderBrush = Brushes.LightGray, BorderThickness = new Thickness(1), Child = _previa, HorizontalAlignment = HorizontalAlignment.Left });
        var ops = new WrapPanel { Margin = new Thickness(0, 8, 0, 0) };
        ops.Children.Add(Campo("Flecha do arco (mm)", _flecha));
        ops.Children.Add(Campo("Altura da empena / chanfro (mm)", _empena));
        ops.Children.Add(Campo("Desnível do topo (mm)", _desnivel));
        ops.Children.Add(Campo("Raio dos cantos (mm)", _raio));
        dir.Children.Add(ops);
        dir.Children.Add(_inferiores);
        dir.Children.Add(_direita);
        raiz.Children.Add(dir);
        Content = raiz;

        _flecha.Text = F(Opcoes.Flecha);
        _empena.Text = F(Opcoes.Empena);
        _desnivel.Text = F(Opcoes.Desnivel);
        _raio.Text = F(Opcoes.RaioCanto);
        foreach (var f in Enum.GetValues<FormatoVao>()) _lista.Items.Add(new ListBoxItem { Content = FormatosVao.Nome(f), Tag = f });
        _lista.SelectionChanged += (_, _) => Desenhar();
        foreach (var t in new[] { _flecha, _empena, _desnivel, _raio }) t.TextChanged += (_, _) => Desenhar();
        _inferiores.Checked += (_, _) => Desenhar();
        _inferiores.Unchecked += (_, _) => Desenhar();
        _direita.Checked += (_, _) => Desenhar();
        _direita.Unchecked += (_, _) => Desenhar();
        _lista.SelectedIndex = (int)FormatoVao.ArcoPleno;
    }

    private static string F(double v) => v.ToString("0", CultureInfo.InvariantCulture);

    private static FrameworkElement Campo(string rotulo, Control c)
    {
        var p = new StackPanel { Margin = new Thickness(0, 0, 16, 6) };
        p.Children.Add(new TextBlock { Text = rotulo, Foreground = Brushes.DimGray });
        p.Children.Add(c);
        return p;
    }

    private bool LerOpcoes()
    {
        static bool N(TextBox t, out double v) =>
            double.TryParse(t.Text.Trim().Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out v) && v >= 0;
        if (!N(_flecha, out var fl) || !N(_empena, out var em) || !N(_desnivel, out var de) || !N(_raio, out var ra))
        {
            _status.Text = "Use números em milímetros nas opções.";
            return false;
        }
        Opcoes.Flecha = fl;
        Opcoes.Empena = em;
        Opcoes.Desnivel = _direita.IsChecked == true ? de : -de;
        Opcoes.RaioCanto = ra;
        Opcoes.CantosInferiores = _inferiores.IsChecked == true;
        _status.Text = "";
        return true;
    }

    private void Desenhar()
    {
        if (_lista.SelectedItem is not ListBoxItem { Tag: FormatoVao f }) return;
        Formato = f;
        _previa.Children.Clear();
        if (!LerOpcoes()) return;
        try
        {
            var pts = FormatosVao.Amostrar(FormatosVao.Contorno(f, _largura, _altura, Opcoes));
            var esc = Math.Min((_previa.Width - 60) / _largura, (_previa.Height - 60) / _altura);
            var ox = (_previa.Width - _largura * esc) / 2;
            var oy = (_previa.Height + _altura * esc) / 2;
            // parede em volta e o recorte (branco) com o formato
            _previa.Children.Add(new Rectangle { Width = _previa.Width, Height = _previa.Height, Fill = new SolidColorBrush(Color.FromRgb(216, 210, 196)) });
            var poligono = new Polygon { Fill = Brushes.White, Stroke = new SolidColorBrush(Color.FromRgb(43, 58, 72)), StrokeThickness = 1.5 };
            foreach (var (u, v) in pts) poligono.Points.Add(new Point(ox + u * esc, oy - v * esc));
            _previa.Children.Add(poligono);
            var ret = new Rectangle
            {
                Width = _largura * esc, Height = _altura * esc, Stroke = Brushes.IndianRed, StrokeDashArray = new DoubleCollection { 4, 3 }, StrokeThickness = 1,
            };
            Canvas.SetLeft(ret, ox);
            Canvas.SetTop(ret, oy - _altura * esc);
            _previa.Children.Add(ret);
        }
        catch (Exception ex)
        {
            _status.Text = ex.Message;
        }
    }

    private void Confirmar()
    {
        if (_lista.SelectedItem is not ListBoxItem { Tag: FormatoVao f } || !LerOpcoes()) return;
        Formato = f;
        DialogResult = true;
    }
}
