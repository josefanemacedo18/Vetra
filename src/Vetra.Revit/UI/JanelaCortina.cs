using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Vetra.Core.Catalogo;
using Vetra.Core.Esquadrias;
using Vetra.Core.Especificacao;
using Vetra.Core.Modelo;
using Vetra.Core.Visualizacao;

namespace Vetra.Revit.UI;

/// <summary>Escolha da esquadria que vai substituir os painéis selecionados da parede cortina.</summary>
public sealed class JanelaCortina : JanelaVetra
{
    public sealed record Opcao(string Texto, EspecificacaoFamilia Spec)
    {
        public override string ToString() => Texto;
    }

    private readonly ConfiguracaoVetra _cfg;
    private readonly double _largura, _altura;
    private readonly ListBox _lista = new();
    private readonly TextBox _busca = new() { Margin = new Thickness(0, 0, 0, 6) };
    private readonly Image _previa = new() { Height = 300, Stretch = Stretch.Uniform };
    private readonly TextBlock _descricao = new() { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 6, 0, 0) };
    private readonly CheckBox _materiais = new() { Content = "Usar os materiais de vidro e montante da parede cortina", IsChecked = true, Margin = new Thickness(0, 6, 0, 0) };
    private readonly CheckBox _regerar = new() { Content = "Gerar a família de novo, mesmo que já esteja no projeto", Margin = new Thickness(0, 4, 0, 0) };
    private readonly List<Opcao> _todas = new();

    public Opcao? Escolha { get; private set; }
    public bool CopiarMateriais => _materiais.IsChecked == true;
    public bool Regerar => _regerar.IsChecked == true;

    public JanelaCortina(ConfiguracaoVetra cfg, string resumo, double largura, double altura, ICollection<string> familiasNoProjeto)
    {
        _cfg = cfg;
        _largura = largura;
        _altura = altura;
        Title = "Vetra — esquadria na parede cortina";
        Width = 1000;
        Height = 680;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;

        foreach (var i in CatalogoVetra.Itens.Where(i => i.Categoria == CategoriaVetra.Cortina && i.CategoriaRevit is CategoriaVetra.Porta or CategoriaVetra.Janela or CategoriaVetra.Cortina))
        {
            var spec = new EspecificacaoFamilia { ReceitaId = i.Id, NomeFamilia = i.Nome };
            var tipo = i.CategoriaRevit switch { CategoriaVetra.Porta => "Porta", CategoriaVetra.Janela => "Janela", _ => "Painel" };
            var marca = familiasNoProjeto.Contains(i.Nome) ? "  ✓ no projeto" : "";
            _todas.Add(new Opcao($"{tipo}: {i.Nome.Replace("Vetra ", "")}{marca}", spec));
        }
        foreach (var b in new BibliotecaGrades(JanelaCriador.PastaBiblioteca).Listar().Where(b => b.Grade.EmCortina))
        {
            var marca = familiasNoProjeto.Contains(b.Grade.Nome) ? "  ✓ no projeto" : "";
            _todas.Add(new Opcao($"★ {b.Grade.Tipo}: {b.Grade.Nome}{marca}", EspecificacaoFamilia.DeGrade(b.Grade)));
        }

        var raiz = new DockPanel { Margin = new Thickness(10) };
        var topo = new TextBlock { Text = resumo, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 0, 0, 8), TextWrapping = TextWrapping.Wrap };
        DockPanel.SetDock(topo, Dock.Top);
        raiz.Children.Add(topo);

        var botoes = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 8, 0, 0) };
        botoes.Children.Add(Botao("Criar nova esquadria...", (_, _) => Criar()));
        botoes.Children.Add(Botao("Aplicar nos painéis", (_, _) => Aplicar(), true));
        botoes.Children.Add(Botao("Cancelar", (_, _) => DialogResult = false));
        DockPanel.SetDock(botoes, Dock.Bottom);
        raiz.Children.Add(botoes);

        var esq = new DockPanel { Width = 380, Margin = new Thickness(0, 0, 10, 0) };
        var rotulo = new TextBlock { Text = "Buscar:", Margin = new Thickness(0, 0, 0, 2) };
        DockPanel.SetDock(rotulo, Dock.Top);
        DockPanel.SetDock(_busca, Dock.Top);
        esq.Children.Add(rotulo);
        esq.Children.Add(_busca);
        esq.Children.Add(_lista);
        DockPanel.SetDock(esq, Dock.Left);
        raiz.Children.Add(esq);

        var dir = new StackPanel();
        dir.Children.Add(new Border { BorderBrush = Brushes.LightGray, BorderThickness = new Thickness(1), Child = _previa, Background = Brushes.White });
        dir.Children.Add(_descricao);
        dir.Children.Add(_materiais);
        dir.Children.Add(_regerar);
        dir.Children.Add(new TextBlock
        {
            Text = "A esquadria entra no lugar do painel como porta ou janela do Revit (aparece nas tabelas de portas e janelas) e assume a largura e a altura da célula da grade. " +
                   "Para voltar ao vidro, use Vetra › Restaurar painel.",
            Foreground = Brushes.DimGray, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 8, 0, 0),
        });
        raiz.Children.Add(dir);
        Content = raiz;

        _busca.TextChanged += (_, _) => Filtrar();
        _lista.SelectionChanged += (_, _) => Mostrar();
        Filtrar();
        if (_lista.Items.Count > 0) _lista.SelectedIndex = 0;
    }

    private void Filtrar()
    {
        var termo = Vetra.Revit.Motor.Texto.SemAcentos(_busca.Text ?? "").ToLowerInvariant().Trim();
        _lista.Items.Clear();
        foreach (var o in _todas)
            if (termo.Length == 0 || termo.Split(' ', StringSplitOptions.RemoveEmptyEntries).All(Vetra.Revit.Motor.Texto.SemAcentos(o.Texto).ToLowerInvariant().Contains))
                _lista.Items.Add(o);
    }

    private void Mostrar()
    {
        if (_lista.SelectedItem is not Opcao o) return;
        try
        {
            var r = o.Spec.Aplicar();
            // prévia no tamanho da primeira célula selecionada
            foreach (var (nome, valor) in new[] { ("Largura", _largura), ("Altura", _altura) })
                if (r.Parametro(nome) is { Formula: null } p && valor > 0) p.Padrao = valor;
            var tipo = new TipoFamilia { Nome = "Prévia" };
            _previa.Source = PreVisualizacao.Criar(Miniatura.Gerar(r, tipo), 560, 300);
            _descricao.Text = $"{r.Nome}\n{r.Descricao}";
        }
        catch (Exception ex)
        {
            _previa.Source = null;
            _descricao.Text = "Não foi possível montar a prévia: " + ex.Message;
        }
    }

    private void Criar()
    {
        var g = new GradeEsquadria
        {
            Nome = "Minha esquadria de cortina", Tipo = TipoEsquadria.Janela, Hospedagem = HospedagemEsquadria.Cortina, Marco = 40, Profundidade = 80,
            Largura = _largura > 0 ? _largura : 1200, Altura = _altura > 0 ? _altura : 2000,
            Raiz = G.Linhas(G.C(), G.C(AberturaCelula.MaximAr)),
        };
        var criador = new JanelaCriador(_cfg, g, mostrarSaida: false) { Owner = this };
        if (criador.ShowDialog() != true || criador.Resultado == null) return;
        var grade = criador.Grade;
        if (!grade.EmCortina)
        {
            MessageBox.Show(this, "Para usar na parede cortina, escolha \"Colocada em: Cortina\" no criador.", "Vetra", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }
        try { new BibliotecaGrades(JanelaCriador.PastaBiblioteca).Salvar(grade); } catch { /* biblioteca é opcional */ }
        var nova = new Opcao($"★ {grade.Tipo}: {grade.Nome}", criador.Resultado);
        _todas.Insert(0, nova);
        _busca.Text = "";
        Filtrar();
        _lista.SelectedItem = nova;
    }

    private void Aplicar()
    {
        if (_lista.SelectedItem is not Opcao o)
        {
            MessageBox.Show(this, "Escolha uma esquadria na lista.", "Vetra");
            return;
        }
        Escolha = o;
        DialogResult = true;
    }

    private static Button Botao(string texto, RoutedEventHandler acao, bool destaque = false)
    {
        var b = new Button { Content = texto, Margin = new Thickness(6, 0, 0, 0), Padding = new Thickness(12, 4, 12, 4) };
        if (destaque) { b.FontWeight = FontWeights.SemiBold; b.IsDefault = true; }
        b.Click += acao;
        return b;
    }
}
