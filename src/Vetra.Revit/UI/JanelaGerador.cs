using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using Vetra.Core.Catalogo;
using Vetra.Core.Especificacao;
using Vetra.Core.Modelo;
using Vetra.Core.Visualizacao;

namespace Vetra.Revit.UI;

/// <summary>Janela principal: catálogo com filtros, pré-visualização, parâmetros, tabela de tipos e geração.</summary>
public sealed class JanelaGerador : JanelaVetra
{
    private const string Todos = "(todos)";

    private readonly ComboBox _categoria = new() { Margin = new Thickness(0, 0, 0, 6) };
    private readonly TextBox _busca = new() { Margin = new Thickness(0, 0, 0, 6) };
    private readonly ComboBox _movimento = Combo();
    private readonly ComboBox _folhas = Combo();
    private readonly ComboBox _material = Combo();
    private readonly ComboBox _uso = Combo();
    private readonly ComboBox _imovel = Combo();
    private readonly ComboBox _recurso = Combo();
    private readonly TextBox _larguraMin = new() { Width = 70 };
    private readonly TextBox _larguraMax = new() { Width = 70 };
    private readonly TextBlock _contagem = new() { Foreground = Brushes.DimGray, Margin = new Thickness(0, 4, 0, 4) };
    private readonly ListBox _lista = new();
    private readonly TextBlock _titulo = new() { FontSize = 18, FontWeight = FontWeights.SemiBold, TextWrapping = TextWrapping.Wrap };
    private readonly TextBlock _descricao = new() { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 4, 0, 8), Foreground = Brushes.DimGray };
    private readonly Image _previa = new() { Height = 240, Stretch = Stretch.Uniform };
    private readonly TextBox _nome = new() { MinWidth = 300 };
    private readonly DataGrid _gradeParams = Grade();
    private readonly DataGrid _gradeTipos = Grade();
    private readonly TextBox _pasta = new() { MinWidth = 380 };
    private readonly CheckBox _carregar = new() { Content = "Carregar no projeto", VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(12, 0, 0, 0) };
    private readonly TextBlock _status = new() { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 6, 0, 0) };
    private readonly DispatcherTimer _atraso = new() { Interval = TimeSpan.FromMilliseconds(350) };
    private readonly StackPanel _formulario = new() { Margin = new Thickness(2, 0, 2, 0) };
    private readonly CheckBox _completa = new()
    {
        Content = "Família completa", VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(12, 0, 0, 0),
        ToolTip = "Mantém todos os parâmetros construtivos (espessuras, perfis, ferragens...) editáveis no Revit. A geração fica bem mais lenta.",
    };
    private readonly ComboBox _tipoMedidas = new() { Width = 220 };
    private readonly List<(Parametro P, TextBox Caixa)> _camposMedida = new();
    private bool _sincronizando;

    private readonly ConfiguracaoVetra _cfg;
    private Receita? _receita;
    private DataTable? _tabParams;
    private DataTable? _tabTipos;

    public EspecificacaoFamilia? Resultado { get; private set; }
    public string PastaSaida => _pasta.Text.Trim();
    public bool Carregar => _carregar.IsChecked == true;

    public JanelaGerador(ConfiguracaoVetra cfg, CategoriaVetra? filtro, EspecificacaoFamilia? inicial = null, bool permitirTrocarModelo = true)
    {
        _cfg = cfg;
        Title = $"Vetra — Gerador de famílias paramétricas ({CatalogoVetra.Itens.Count} modelos)";
        Width = 1280;
        Height = 860;
        MinWidth = 980;
        MinHeight = 640;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        _pasta.Text = cfg.PastaSaida;
        _carregar.IsChecked = cfg.CarregarNoProjeto;
        _completa.IsChecked = cfg.FamiliaCompleta;
        _atraso.Tick += (_, _) => { _atraso.Stop(); AtualizarPrevia(); };

        var raiz = new Grid { Margin = new Thickness(12) };
        raiz.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(340) });
        raiz.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(12) });
        raiz.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

        // ---------------- esquerda: catálogo e filtros
        var esq = new DockPanel();
        _categoria.Items.Add("Todas as categorias");
        foreach (var c in Enum.GetValues<CategoriaVetra>()) _categoria.Items.Add(CatalogoVetra.NomeCategoria(c));
        _categoria.SelectedIndex = filtro.HasValue ? (int)filtro.Value + 1 : 0;
        var topo = new StackPanel();
        topo.Children.Add(_categoria);
        topo.Children.Add(new TextBlock { Text = "Buscar (nome, código, palavra-chave)", Foreground = Brushes.DimGray });
        topo.Children.Add(_busca);
        var filtros = new StackPanel();
        PreencherFiltros();
        filtros.Children.Add(Linha("Movimento", _movimento));
        filtros.Children.Add(Linha("Folhas", _folhas));
        filtros.Children.Add(Linha("Material", _material));
        filtros.Children.Add(Linha("Tipo de imóvel", _imovel));
        filtros.Children.Add(Linha("Uso", _uso));
        filtros.Children.Add(Linha("Recurso", _recurso));
        var faixa = new StackPanel { Orientation = Orientation.Horizontal };
        faixa.Children.Add(_larguraMin);
        faixa.Children.Add(new TextBlock { Text = " a ", VerticalAlignment = VerticalAlignment.Center });
        faixa.Children.Add(_larguraMax);
        faixa.Children.Add(new TextBlock { Text = " " + cfg.Unidade, VerticalAlignment = VerticalAlignment.Center });
        filtros.Children.Add(Linha("Largura", faixa));
        filtros.Children.Add(Botao("Limpar filtros", (_, _) => LimparFiltros()));
        topo.Children.Add(new Expander { Header = "Filtros", Content = filtros, IsExpanded = true, Margin = new Thickness(0, 0, 0, 4) });
        topo.Children.Add(_contagem);
        DockPanel.SetDock(topo, Dock.Top);
        esq.Children.Add(topo);
        esq.Children.Add(_lista);
        Grid.SetColumn(esq, 0);
        raiz.Children.Add(esq);
        foreach (var cb in new[] { _categoria, _movimento, _folhas, _material, _uso, _imovel, _recurso }) cb.SelectionChanged += (_, _) => Filtrar();
        foreach (var tb in new[] { _busca, _larguraMin, _larguraMax }) tb.TextChanged += (_, _) => Filtrar();
        _lista.SelectionChanged += (_, _) => Selecionar();

        // ---------------- direita: detalhes
        var dir = new DockPanel();
        var cabecalho = new Grid();
        cabecalho.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        cabecalho.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(520) });
        var info = new StackPanel { Margin = new Thickness(0, 0, 12, 0) };
        info.Children.Add(_titulo);
        info.Children.Add(_descricao);
        var linhaNome = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 8) };
        linhaNome.Children.Add(new TextBlock { Text = "Nome da família:", VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 8, 0) });
        linhaNome.Children.Add(_nome);
        info.Children.Add(linhaNome);
        cabecalho.Children.Add(info);
        var legenda = new TextBlock
        {
            Text = "Símbolos: as linhas se encontram no lado das dobradiças (giro), em cima (maxim-ar) ou embaixo (basculante); seta = correr.",
            FontSize = 11, Foreground = Brushes.DimGray, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(6, 2, 6, 4),
        };
        var previaComLegenda = new StackPanel();
        previaComLegenda.Children.Add(_previa);
        previaComLegenda.Children.Add(legenda);
        var moldura = new Border { BorderBrush = Brushes.LightGray, BorderThickness = new Thickness(1), Child = previaComLegenda, Background = Brushes.White };
        Grid.SetColumn(moldura, 1);
        cabecalho.Children.Add(moldura);
        DockPanel.SetDock(cabecalho, Dock.Top);
        dir.Children.Add(cabecalho);

        var rodape = new StackPanel { Margin = new Thickness(0, 8, 0, 0) };
        var linhaPasta = new StackPanel { Orientation = Orientation.Horizontal };
        linhaPasta.Children.Add(new TextBlock { Text = "Pasta de saída:", VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 8, 0) });
        linhaPasta.Children.Add(_pasta);
        linhaPasta.Children.Add(Botao("...", (_, _) => EscolherPasta(), 32));
        linhaPasta.Children.Add(_carregar);
        linhaPasta.Children.Add(_completa);
        rodape.Children.Add(linhaPasta);
        var botoes = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 8, 0, 0) };
        botoes.Children.Add(Botao("Personalizar no criador...", (_, _) => AbrirCriador()));
        botoes.Children.Add(Botao("Validar", (_, _) => Validar(true)));
        botoes.Children.Add(Botao("Gerar família", (_, _) => Gerar(), destaque: true));
        botoes.Children.Add(Botao("Cancelar", (_, _) => { DialogResult = false; }));
        rodape.Children.Add(botoes);
        rodape.Children.Add(_status);
        DockPanel.SetDock(rodape, Dock.Bottom);
        dir.Children.Add(rodape);

        var abas = new TabControl { Margin = new Thickness(0, 8, 0, 0) };
        // aba simples: medidas, desenho, peças e materiais; todos os parâmetros ficam em "Avançado"
        _gradeParams.MaxHeight = 420;
        var avancado = new Expander
        {
            Header = "Avançado: todos os parâmetros (marque \"Editável no Revit\" para manter uma medida construtiva na família)",
            Content = _gradeParams, IsExpanded = false, Margin = new Thickness(0, 12, 0, 0),
        };
        var conteudo = new StackPanel();
        conteudo.Children.Add(_formulario);
        conteudo.Children.Add(avancado);
        abas.Items.Add(new TabItem { Header = "Opções", Content = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Content = conteudo, Padding = new Thickness(4) } });
        _gradeParams.CellEditEnding += (_, _) => Dispatcher.BeginInvoke(new Action(SincronizarFormulario), DispatcherPriority.Background);
        _gradeTipos.CellEditEnding += (_, _) => Dispatcher.BeginInvoke(new Action(SincronizarFormulario), DispatcherPriority.Background);
        _gradeTipos.SelectionChanged += (_, _) => { if (!_sincronizando && _gradeTipos.SelectedIndex >= 0) _tipoMedidas.SelectedIndex = _gradeTipos.SelectedIndex; };
        _tipoMedidas.SelectionChanged += (_, _) =>
        {
            if (_sincronizando || _tipoMedidas.SelectedIndex < 0) return;
            _gradeTipos.SelectedIndex = _tipoMedidas.SelectedIndex;
            SincronizarFormulario();
        };
        var painelTipos = new DockPanel();
        var botoesTipos = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 6) };
        botoesTipos.Children.Add(Botao("Tamanhos comuns", (_, _) => TamanhosComuns()));
        botoesTipos.Children.Add(Botao("Adicionar tipo", (_, _) => AdicionarTipo()));
        botoesTipos.Children.Add(Botao("Remover tipo", (_, _) => RemoverTipo()));
        botoesTipos.Children.Add(Botao("Importar CSV", (_, _) => ImportarCsv()));
        botoesTipos.Children.Add(Botao("Exportar CSV", (_, _) => ExportarCsv()));
        botoesTipos.Children.Add(Botao("Adicionar coluna", (_, _) => AdicionarColuna()));
        DockPanel.SetDock(botoesTipos, Dock.Top);
        painelTipos.Children.Add(botoesTipos);
        painelTipos.Children.Add(_gradeTipos);
        abas.Items.Add(new TabItem { Header = "Tipos", Content = painelTipos });
        dir.Children.Add(abas);
        Grid.SetColumn(dir, 2);
        raiz.Children.Add(dir);
        Content = raiz;

        foreach (var g in new[] { _gradeParams, _gradeTipos })
        {
            g.CellEditEnding += (_, _) => { _atraso.Stop(); _atraso.Start(); };
            g.SelectionChanged += (_, _) => { _atraso.Stop(); _atraso.Start(); };
        }

        Filtrar();
        if (inicial != null)
        {
            var item = _lista.Items.Cast<ItemLista>().FirstOrDefault(i => i.Item.Id == inicial.ReceitaId);
            if (item == null)
            {
                LimparFiltros();
                _categoria.SelectedIndex = 0;
                Filtrar();
                item = _lista.Items.Cast<ItemLista>().FirstOrDefault(i => i.Item.Id == inicial.ReceitaId);
            }
            if (item != null)
            {
                _lista.SelectedItem = item;
                Preencher(inicial);
            }
            if (!permitirTrocarModelo)
            {
                _lista.IsEnabled = false;
                _categoria.IsEnabled = false;
                _busca.IsEnabled = false;
            }
        }
        else if (_lista.Items.Count > 0) _lista.SelectedIndex = 0;
    }

    private sealed record ItemLista(ItemCatalogo Item)
    {
        public override string ToString() => $"{Item.Nome.Replace("Vetra ", "")}   [{Item.Id}]";
    }

    private static ComboBox Combo() => new() { Width = 230 };

    private static UIElement Linha(string rotulo, UIElement e)
    {
        var p = new DockPanel { Margin = new Thickness(0, 0, 0, 4) };
        var t = new TextBlock { Text = rotulo, Width = 80, VerticalAlignment = VerticalAlignment.Center };
        DockPanel.SetDock(t, Dock.Left);
        p.Children.Add(t);
        p.Children.Add(e);
        return p;
    }

    private static DataGrid Grade()
    {
        var g = new DataGrid
        {
            AutoGenerateColumns = true, CanUserAddRows = false, CanUserDeleteRows = false, HeadersVisibility = DataGridHeadersVisibility.Column,
            SelectionMode = DataGridSelectionMode.Single, AlternatingRowBackground = new SolidColorBrush(Color.FromRgb(245, 247, 250)),
        };
        g.AutoGeneratingColumn += (_, e) =>
        {
            if (e.PropertyName is "Parâmetro" or "Unidade" or "Descrição" or "Grupo") e.Column.IsReadOnly = true;
            if (e.PropertyName == "Descrição") e.Column.Width = new DataGridLength(1, DataGridLengthUnitType.Star);
        };
        return g;
    }

    private static Button Botao(string texto, RoutedEventHandler acao, double largura = 0, bool destaque = false)
    {
        var b = new Button { Content = texto, Margin = new Thickness(4, 0, 0, 0), Padding = new Thickness(12, 4, 12, 4) };
        if (largura > 0) { b.Width = largura; b.Padding = new Thickness(0); }
        if (destaque) { b.FontWeight = FontWeights.SemiBold; b.IsDefault = true; }
        b.Click += acao;
        return b;
    }

    // ------------------------------------------------------------------ filtros

    private void PreencherFiltros()
    {
        void Encher(ComboBox cb, IEnumerable<string> valores)
        {
            cb.Items.Clear();
            cb.Items.Add(Todos);
            foreach (var v in valores.Where(v => !string.IsNullOrWhiteSpace(v)).Distinct().OrderBy(v => v)) cb.Items.Add(v);
            cb.SelectedIndex = 0;
        }
        var itens = CatalogoVetra.Itens;
        Encher(_movimento, itens.Select(i => i.Facetas.Movimento));
        _folhas.Items.Clear();
        foreach (var f in new[] { Todos, "Sem folha / fixa", "1", "2", "3", "4", "5 ou mais" }) _folhas.Items.Add(f);
        _folhas.SelectedIndex = 0;
        Encher(_material, itens.Select(i => i.Facetas.Material));
        Encher(_uso, itens.Select(i => i.Facetas.Uso));
        _imovel.Items.Clear();
        _imovel.Items.Add(Todos);
        foreach (var u in UsosImovel.Todos) _imovel.Items.Add(u);
        _imovel.SelectedIndex = 0;
        Encher(_recurso, itens.SelectMany(i => i.Facetas.Recursos));
    }

    private void LimparFiltros()
    {
        foreach (var cb in new[] { _movimento, _folhas, _material, _uso, _imovel, _recurso }) cb.SelectedIndex = 0;
        _larguraMin.Text = "";
        _larguraMax.Text = "";
        _busca.Text = "";
    }

    private double? Numero(TextBox t) =>
        double.TryParse(t.Text.Trim().Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out var v) ? v * _cfg.FatorUnidade : null;

    private bool Passa(ItemCatalogo i)
    {
        var f = i.Facetas;
        string? Sel(ComboBox cb) => cb.SelectedItem as string is { } s && s != Todos ? s : null;
        if (_categoria.SelectedIndex > 0 && i.Categoria != (CategoriaVetra)(_categoria.SelectedIndex - 1)) return false;
        if (Sel(_movimento) is { } mv && f.Movimento != mv) return false;
        if (Sel(_material) is { } mt && f.Material != mt) return false;
        if (Sel(_uso) is { } us && f.Uso != us) return false;
        if (Sel(_imovel) is { } im && !f.Usos.Contains(im)) return false;
        if (Sel(_recurso) is { } rc && !f.Recursos.Contains(rc)) return false;
        switch (Sel(_folhas))
        {
            case "Sem folha / fixa" when f.Folhas != 0: return false;
            case "5 ou mais" when f.Folhas < 5: return false;
            case { } n when int.TryParse(n, out var k) && f.Folhas != k: return false;
        }
        if (Numero(_larguraMin) is { } lmin && f.LarguraMax < lmin) return false;
        if (Numero(_larguraMax) is { } lmax && f.LarguraMin > lmax) return false;
        var termo = Vetra.Revit.Motor.Texto.SemAcentos(_busca.Text ?? "").ToLowerInvariant().Trim();
        if (termo.Length == 0) return true;
        var texto = Vetra.Revit.Motor.Texto.SemAcentos(f.TextoBusca).ToLowerInvariant();
        return termo.Split(' ', StringSplitOptions.RemoveEmptyEntries).All(texto.Contains);
    }

    private void Filtrar()
    {
        var atual = (_lista.SelectedItem as ItemLista)?.Item.Id;
        _lista.Items.Clear();
        foreach (var i in CatalogoVetra.Itens.Where(Passa)) _lista.Items.Add(new ItemLista(i));
        _contagem.Text = $"{_lista.Items.Count} de {CatalogoVetra.Itens.Count} modelos";
        var sel = _lista.Items.Cast<ItemLista>().FirstOrDefault(x => x.Item.Id == atual);
        if (sel != null) _lista.SelectedItem = sel;
    }

    private void Selecionar()
    {
        if (_lista.SelectedItem is not ItemLista item) return;
        _receita = CatalogoVetra.Criar(item.Item.Id);
        _titulo.Text = _receita.Nome;
        var f = item.Item.Facetas;
        _descricao.Text = $"{CatalogoVetra.NomeCategoria(item.Item.Categoria)} › {_receita.Grupo}\n{_receita.Descricao}\n" +
                          $"Movimento: {f.Movimento}{(f.Folhas > 0 ? $" · {f.Folhas} folha(s)" : "")} · {f.Material}\n" +
                          $"Indicado para: {string.Join(", ", f.Usos)}\n" +
                          ResumoFamilia(_receita);
        _nome.Text = _receita.Nome;
        try
        {
            MontarTabelas(_receita);
            _status.Text = "";
        }
        catch (Exception ex)
        {
            // falha ao montar a tela de um modelo não pode derrubar a janela (nem o Revit)
            JanelaVetra.Registrar(ex);
            _status.Foreground = Brushes.Firebrick;
            _status.Text = "Não foi possível montar as opções deste modelo: " + ex.Message;
        }
        AtualizarPrevia();
    }

    /// <summary>Tamanho da família que será gerada (simplificada, a não ser que "Família completa" esteja marcada).</summary>
    private string ResumoFamilia(Receita r)
    {
        if (_completa.IsChecked == true) return $"Família completa: {r.Parametros.Count} parâmetros · {r.Formas.Count} formas · {r.Planos.Count} planos";
        try
        {
            var s = Vetra.Core.Construcao.Simplificador.Simplificar(r);
            var visiveis = s.Parametros.Count(p => p.Grupo != GrupoParametro.Interno);
            return $"Família gerada: {visiveis} parâmetros · {s.Formas.Count} formas · {s.Planos.Count} planos (o modelo completo tem {r.Parametros.Count} parâmetros)";
        }
        catch
        {
            return $"{r.Parametros.Count} parâmetros · {r.Formas.Count} formas";
        }
    }

    private void AtualizarPrevia()
    {
        if (_receita == null) return;
        try
        {
            var erros = new List<string>();
            var r = Especificacao(erros, confirmarEdicao: false)?.Aplicar() ?? _receita;
            var idx = _gradeTipos.SelectedIndex;
            var tipo = idx >= 0 && idx < r.Tipos.Count ? r.Tipos[idx] : r.Tipos.FirstOrDefault();
            _previa.Source = PreVisualizacao.Criar(Miniatura.Gerar(r, tipo));
        }
        catch
        {
            // valores inválidos em edição: mantém a prévia anterior
        }
    }

    // ------------------------------------------------------------------ tabelas

    private string Unidade(TipoParametro t) => t switch
    {
        TipoParametro.Comprimento => _cfg.Unidade,
        TipoParametro.Angulo => "°",
        TipoParametro.Inteiro => "nº",
        TipoParametro.SimNao => "sim/não",
        TipoParametro.Material => "material",
        TipoParametro.Texto => "texto",
        _ => "",
    };

    private static string Grupo(GrupoParametro g) => g switch
    {
        GrupoParametro.Dimensoes => "Dimensões",
        GrupoParametro.Construcao => "Construção",
        GrupoParametro.Materiais => "Materiais",
        GrupoParametro.Visibilidade => "Visibilidade",
        GrupoParametro.Dados => "Dados",
        GrupoParametro.Identidade => "Identidade",
        _ => "Interno",
    };

    private string Formatar(Parametro p, double v) => p.Tipo switch
    {
        TipoParametro.SimNao => v != 0 ? "Sim" : "Não",
        TipoParametro.Comprimento => (v / _cfg.FatorUnidade).ToString("0.###", CultureInfo.CurrentCulture),
        _ => v.ToString("0.###", CultureInfo.CurrentCulture),
    };

    private string ValorTexto(Parametro p) => p.Tipo is TipoParametro.Material or TipoParametro.Texto ? p.PadraoTexto ?? "" : Formatar(p, p.Padrao);

    private void MontarTabelas(Receita r)
    {
        _tabParams = new DataTable();
        foreach (var c in new[] { "Parâmetro", "Valor", "Unidade", "Grupo" }) _tabParams.Columns.Add(c);
        _tabParams.Columns.Add(ColunaEditavel, typeof(bool));
        _tabParams.Columns.Add("Descrição");
        var sobrescritos = r.Tipos.SelectMany(t => t.Valores.Keys).ToHashSet();
        var op = new Vetra.Core.Construcao.OpcoesSimplificacao();
        foreach (var p in r.Parametros.Where(p => p.PodeEditar && p.Grupo != GrupoParametro.Interno))
            _tabParams.Rows.Add(p.Nome, ValorTexto(p), Unidade(p.Tipo), Grupo(p.Grupo),
                Vetra.Core.Construcao.Simplificador.Essencial(p, op, sobrescritos), p.Descricao ?? "");
        _gradeParams.ItemsSource = _tabParams.DefaultView;

        var colunas = r.Parametros.Where(p => p.ColunaDeTipo && p.PodeEditar).Select(p => p.Nome)
            .Concat(r.Tipos.SelectMany(t => t.Valores.Keys)).Distinct().ToList();
        _tabTipos = new DataTable();
        _tabTipos.Columns.Add("Nome");
        foreach (var c in colunas) _tabTipos.Columns.Add(c);
        foreach (var t in r.Tipos)
        {
            var a = AvaliacaoReceita.Avaliar(r, t);
            var linha = _tabTipos.NewRow();
            linha["Nome"] = t.Nome;
            foreach (var c in colunas) linha[c] = Formatar(r.Parametro(c)!, a.Numero(c));
            _tabTipos.Rows.Add(linha);
        }
        _gradeTipos.ItemsSource = _tabTipos.DefaultView;
        MontarFormulario(r);
    }

    private const string ColunaEditavel = "Editável no Revit";

    // ------------------------------------------------------------------ formulário simples

    private DataRow? LinhaParametro(string nome) =>
        _tabParams?.Rows.Cast<DataRow>().FirstOrDefault(l => l.RowState != DataRowState.Deleted && (string)l["Parâmetro"] == nome);

    private List<DataRow> LinhasTipo() =>
        _tabTipos?.Rows.Cast<DataRow>().Where(l => l.RowState != DataRowState.Deleted).ToList() ?? new List<DataRow>();

    /// <summary>Medida: vai para o tipo escolhido quando é coluna da tabela de tipos; senão, para o valor padrão.</summary>
    private void MudarMedida(string nome, string valor)
    {
        if (_sincronizando) return;
        var tipos = LinhasTipo();
        var i = Math.Max(0, _tipoMedidas.SelectedIndex);
        if (_tabTipos != null && _tabTipos.Columns.Contains(nome) && i < tipos.Count) tipos[i][nome] = valor;
        else if (LinhaParametro(nome) is { } l) l["Valor"] = valor;
        _atraso.Stop();
        _atraso.Start();
    }

    private void MudarParametro(string nome, string valor)
    {
        if (_sincronizando || LinhaParametro(nome) is not { } l) return;
        l["Valor"] = valor;
        _atraso.Stop();
        _atraso.Start();
    }

    private static FrameworkElement Campo(string rotulo, FrameworkElement controle, string? ajuda = null)
    {
        var p = new StackPanel { Margin = new Thickness(0, 0, 16, 8), ToolTip = ajuda };
        p.Children.Add(new TextBlock { Text = rotulo, Foreground = Brushes.DimGray, Margin = new Thickness(0, 0, 0, 2) });
        p.Children.Add(controle);
        return p;
    }

    private void Secao(string titulo, string? dica = null)
    {
        _formulario.Children.Add(new TextBlock
        {
            Text = titulo, FontWeight = FontWeights.SemiBold, FontSize = 13, Foreground = new SolidColorBrush(Color.FromRgb(31, 78, 121)),
            Margin = new Thickness(0, 10, 0, 2),
        });
        if (dica != null) _formulario.Children.Add(new TextBlock { Text = dica, Foreground = Brushes.Gray, FontSize = 11, Margin = new Thickness(0, 0, 0, 6), TextWrapping = TextWrapping.Wrap });
    }

    /// <summary>Tela simples: só o que se escolhe ao gerar (medidas, desenho, peças e materiais).</summary>
    private void MontarFormulario(Receita r)
    {
        _sincronizando = true;
        try
        {
            _formulario.Children.Clear();
            _camposMedida.Clear();
            var ess = Essenciais.Classificar(r);

            Secao("Medidas", "Valem para o tipo escolhido; a família é gerada com todos os tipos da aba Tipos.");
            var medidas = new WrapPanel();
            _tipoMedidas.ItemsSource = LinhasTipo().Select(l => l["Nome"]?.ToString() ?? "").ToList();
            _tipoMedidas.SelectedIndex = Math.Max(0, _gradeTipos.SelectedIndex);
            // o seletor de tipo é o mesmo controle a cada família: sai do formulário anterior antes de entrar no novo
            // (um controle WPF só pode ter um pai; sem isso a troca de família gerava erro)
            if (_tipoMedidas.Parent is Panel anterior) anterior.Children.Remove(_tipoMedidas);
            medidas.Children.Add(Campo("Tipo", _tipoMedidas));
            foreach (var p in ess.Dimensoes)
            {
                var caixa = new TextBox { Width = 90 };
                caixa.TextChanged += (_, _) => MudarMedida(p.Nome, caixa.Text);
                _camposMedida.Add((p, caixa));
                medidas.Children.Add(Campo($"{Essenciais.Rotulo(p.Nome)} ({Unidade(p.Tipo)})", caixa, p.Descricao));
            }
            _formulario.Children.Add(medidas);
            var tamanhos = Essenciais.TamanhosComuns(r);
            if (tamanhos.Count > 0 && r.Parametro("Largura") != null && r.Parametro("Altura") != null)
            {
                var linha = new WrapPanel { Margin = new Thickness(0, 0, 0, 4) };
                linha.Children.Add(new TextBlock { Text = "Tamanhos comuns:", Foreground = Brushes.DimGray, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 4, 0) });
                foreach (var (w, h) in tamanhos)
                {
                    var b = new Button { Content = $"{w / _cfg.FatorUnidade:0.##} x {h / _cfg.FatorUnidade:0.##}", Margin = new Thickness(0, 0, 4, 4), Padding = new Thickness(8, 2, 8, 2) };
                    b.Click += (_, _) =>
                    {
                        var p = r.Parametro("Largura")!;
                        MudarMedida("Largura", Formatar(p, w));
                        MudarMedida("Altura", Formatar(r.Parametro("Altura")!, h));
                        SincronizarFormulario();
                    };
                    linha.Children.Add(b);
                }
                _formulario.Children.Add(linha);
            }

            if (ess.Escolhas.Count > 0)
            {
                Secao("Desenho");
                var w = new WrapPanel();
                foreach (var (p, ops) in ess.Escolhas)
                {
                    var cb = new ComboBox { Width = 220, ItemsSource = ops.Select(o => o.Rotulo).ToList() };
                    var atual = int.TryParse(LinhaParametro(p.Nome)?["Valor"]?.ToString(), out var v) ? v : (int)p.Padrao;
                    cb.SelectedIndex = ops.FindIndex(o => o.Valor == atual);
                    cb.SelectionChanged += (_, _) => { if (cb.SelectedIndex >= 0) MudarParametro(p.Nome, ops[cb.SelectedIndex].Valor.ToString(CultureInfo.InvariantCulture)); };
                    w.Children.Add(Campo(Essenciais.Rotulo(p.Nome), cb, p.Descricao));
                }
                _formulario.Children.Add(w);
            }

            if (ess.Pecas.Count > 0)
            {
                Secao("Peças incluídas", "Desmarcadas não são geradas (a família fica mais leve).");
                var w = new WrapPanel();
                foreach (var p in ess.Pecas)
                {
                    var marcado = (LinhaParametro(p.Nome)?["Valor"]?.ToString() ?? "") == "Sim";
                    var c = new CheckBox { Content = Essenciais.Rotulo(p.Nome), IsChecked = marcado, Margin = new Thickness(0, 0, 18, 6), ToolTip = p.Descricao };
                    c.Checked += (_, _) => MudarParametro(p.Nome, "Sim");
                    c.Unchecked += (_, _) => MudarParametro(p.Nome, "Não");
                    w.Children.Add(c);
                }
                _formulario.Children.Add(w);
            }

            if (ess.Materiais.Count > 0)
            {
                Secao("Materiais", "Nome do material no projeto (criado se não existir).");
                var w = new WrapPanel();
                foreach (var p in ess.Materiais)
                {
                    var t = new TextBox { Width = 200, Text = LinhaParametro(p.Nome)?["Valor"]?.ToString() ?? "" };
                    t.TextChanged += (_, _) => MudarParametro(p.Nome, t.Text);
                    w.Children.Add(Campo(Essenciais.Rotulo(p.Nome.Replace("Material_", "")), t));
                }
                _formulario.Children.Add(w);
            }
        }
        finally
        {
            _sincronizando = false;
        }
        SincronizarFormulario();
    }

    /// <summary>Atualiza as caixas de medida com o tipo escolhido (depois de editar as tabelas ou trocar de tipo).</summary>
    private void SincronizarFormulario()
    {
        if (_receita == null) return;
        _sincronizando = true;
        try
        {
            var tipos = LinhasTipo();
            var nomes = tipos.Select(l => l["Nome"]?.ToString() ?? "").ToList();
            var i = Math.Max(0, Math.Min(_tipoMedidas.SelectedIndex, nomes.Count - 1));
            if (!(_tipoMedidas.ItemsSource is List<string> atuais && atuais.SequenceEqual(nomes)))
            {
                _tipoMedidas.ItemsSource = nomes;
                _tipoMedidas.SelectedIndex = i;
            }
            foreach (var (p, caixa) in _camposMedida)
            {
                var texto = _tabTipos != null && _tabTipos.Columns.Contains(p.Nome) && i < tipos.Count
                    ? tipos[i][p.Nome]?.ToString()
                    : LinhaParametro(p.Nome)?["Valor"]?.ToString();
                if (caixa.Text != texto) caixa.Text = texto ?? "";
            }
        }
        finally
        {
            _sincronizando = false;
        }
    }

    /// <summary>Substitui os tipos pelos tamanhos comuns de mercado da categoria.</summary>
    private void TamanhosComuns()
    {
        if (_receita == null || _tabTipos == null) return;
        var tamanhos = Essenciais.TamanhosComuns(_receita);
        if (tamanhos.Count == 0 || !_tabTipos.Columns.Contains("Largura") || !_tabTipos.Columns.Contains("Altura"))
        {
            _status.Foreground = Brushes.DimGray;
            _status.Text = "Não há tamanhos comuns definidos para este modelo.";
            return;
        }
        var modelo = LinhasTipo().FirstOrDefault()?.ItemArray;
        foreach (var l in LinhasTipo()) l.Delete();
        foreach (var (w, h) in tamanhos)
        {
            var linha = _tabTipos.NewRow();
            if (modelo != null) linha.ItemArray = (object?[])modelo.Clone();
            linha["Nome"] = $"{w:0000} x {h:0000}";
            linha["Largura"] = Formatar(_receita.Parametro("Largura")!, w);
            linha["Altura"] = Formatar(_receita.Parametro("Altura")!, h);
            _tabTipos.Rows.Add(linha);
        }
        _tipoMedidas.SelectedIndex = 0;
        SincronizarFormulario();
        _atraso.Stop();
        _atraso.Start();
    }

    private void Preencher(EspecificacaoFamilia e)
    {
        if (_receita == null) return;
        var r = e.Aplicar();
        _receita = r;
        _nome.Text = r.Nome;
        MontarTabelas(r);
        foreach (var n in e.Editaveis ?? new List<string>())
            if (LinhaParametro(n) is { } l) l[ColunaEditavel] = true;
        AtualizarPrevia();
    }

    private bool TentarNumero(Parametro p, string s, out double v)
    {
        s = (s ?? "").Trim();
        if (p.Tipo == TipoParametro.SimNao)
        {
            var n = Vetra.Revit.Motor.Texto.SemAcentos(s).ToLowerInvariant();
            if (n is "sim" or "s" or "yes" or "true" or "1" or "verdadeiro") { v = 1; return true; }
            if (n is "nao" or "n" or "no" or "false" or "0" or "falso" or "") { v = 0; return true; }
            v = 0;
            return false;
        }
        var ok = double.TryParse(s, NumberStyles.Float, CultureInfo.CurrentCulture, out v)
                 || double.TryParse(s.Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out v);
        if (ok && p.Tipo == TipoParametro.Comprimento) v *= _cfg.FatorUnidade;
        return ok;
    }

    /// <summary>Monta a especificação a partir do que está nas tabelas (valores em milímetros).</summary>
    private EspecificacaoFamilia? Especificacao(List<string> erros, bool confirmarEdicao = true)
    {
        if (_receita == null || _tabParams == null || _tabTipos == null) return null;
        if (confirmarEdicao)
        {
            _gradeParams.CommitEdit(DataGridEditingUnit.Row, true);
            _gradeTipos.CommitEdit(DataGridEditingUnit.Row, true);
        }
        var original = CatalogoVetra.Criar(_receita.Id);
        var e = new EspecificacaoFamilia { ReceitaId = _receita.Id, NomeFamilia = _nome.Text.Trim() };
        foreach (DataRow linha in _tabParams.Rows)
        {
            var nome = (string)linha["Parâmetro"];
            var p = original.Parametro(nome);
            if (p == null) continue;
            var s = linha["Valor"]?.ToString() ?? "";
            if (p.Tipo is TipoParametro.Material or TipoParametro.Texto)
            {
                if (s != (p.PadraoTexto ?? "")) e.Textos[nome] = s;
            }
            else if (TentarNumero(p, s, out var v))
            {
                if (Math.Abs(v - p.Padrao) > 1e-6) e.Valores[nome] = v;
            }
            else erros.Add($"Valor inválido para {nome}: '{s}'.");
        }
        var editaveis = new List<string>();
        var sobrescritos = original.Tipos.SelectMany(t => t.Valores.Keys).ToHashSet();
        var opcoes = new Vetra.Core.Construcao.OpcoesSimplificacao();
        foreach (DataRow linha in _tabParams.Rows)
        {
            var nome = (string)linha["Parâmetro"];
            if (linha[ColunaEditavel] is true && original.Parametro(nome) is { } p && !Vetra.Core.Construcao.Simplificador.Essencial(p, opcoes, sobrescritos))
                editaveis.Add(nome);
        }
        e.Editaveis = editaveis.Count > 0 ? editaveis : null;
        e.Tipos = new List<TipoFamilia>();
        foreach (DataRow linha in _tabTipos.Rows)
        {
            if (linha.RowState == DataRowState.Deleted) continue;
            var t = new TipoFamilia { Nome = linha["Nome"]?.ToString()?.Trim() ?? "" };
            if (t.Nome.Length == 0) { erros.Add("Há tipo sem nome."); continue; }
            foreach (DataColumn c in _tabTipos.Columns)
            {
                if (c.ColumnName == "Nome") continue;
                var p = original.Parametro(c.ColumnName);
                var s = linha[c]?.ToString() ?? "";
                if (p == null || s.Trim().Length == 0) continue;
                if (TentarNumero(p, s, out var v)) t.Valores[c.ColumnName] = v;
                else erros.Add($"Tipo {t.Nome}: valor inválido em {c.ColumnName}.");
            }
            e.Tipos.Add(t);
        }
        if (e.Tipos.Count == 0) erros.Add("A família precisa de pelo menos um tipo.");
        if (e.Tipos.GroupBy(t => t.Nome).Any(g => g.Count() > 1)) erros.Add("Há tipos com o mesmo nome.");
        if (string.IsNullOrWhiteSpace(e.NomeFamilia)) erros.Add("Informe o nome da família.");
        return e;
    }

    private bool Validar(bool avisarOk)
    {
        var erros = new List<string>();
        var e = Especificacao(erros);
        if (e != null && erros.Count == 0)
        {
            try { erros.AddRange(e.AplicarEValidar().Erros); }
            catch (Exception ex) { erros.Add(ex.Message); }
        }
        AtualizarPrevia();
        if (erros.Count > 0)
        {
            _status.Foreground = Brushes.Firebrick;
            _status.Text = string.Join("\n", erros.Take(12)) + (erros.Count > 12 ? $"\n... e mais {erros.Count - 12}." : "");
            return false;
        }
        _status.Foreground = Brushes.SeaGreen;
        _status.Text = avisarOk ? "Especificação válida: todas as fórmulas, cotas e perfis conferem em todos os tipos." : "";
        return true;
    }

    /// <summary>Abre o criador de esquadrias com o modelo selecionado (modelos de grade) ou com uma esquadria do mesmo tipo e tamanho.</summary>
    private void AbrirCriador()
    {
        var item = (_lista.SelectedItem as ItemLista)?.Item;
        var g = item == null ? null : Vetra.Core.Esquadrias.ModelosGrade.Grade(item.Id);
        if (g == null && _receita != null)
        {
            var a = AvaliacaoReceita.Avaliar(_receita);
            double N(string p) => _receita.Parametro(p) != null ? a.Numero(p) : 0;
            var porta = _receita.Categoria == CategoriaVetra.Porta;
            var cortina = _receita.Modelo is ModeloFamilia.PainelCortina or ModeloFamilia.PortaCortina;
            g = new Vetra.Core.Esquadrias.GradeEsquadria
            {
                Nome = _receita.Nome + " personalizada",
                Tipo = porta ? Vetra.Core.Esquadrias.TipoEsquadria.Porta : _receita.Categoria == CategoriaVetra.Cortina ? Vetra.Core.Esquadrias.TipoEsquadria.Painel : Vetra.Core.Esquadrias.TipoEsquadria.Janela,
                Hospedagem = cortina || _receita.Categoria == CategoriaVetra.Cortina ? Vetra.Core.Esquadrias.HospedagemEsquadria.Cortina : Vetra.Core.Esquadrias.HospedagemEsquadria.Parede,
                Largura = N("Largura") > 0 ? N("Largura") : 1200,
                Altura = N("Altura") > 0 ? N("Altura") : (porta ? 2100 : 1200),
                Raiz = porta ? Vetra.Core.Esquadrias.G.C(Vetra.Core.Esquadrias.AberturaCelula.PortaGiroEsquerda, Vetra.Core.Esquadrias.PreenchimentoCelula.Cego)
                    : Vetra.Core.Esquadrias.G.C(),
            };
            if (porta && g.Altura < 1800) g.Altura = 2100;
        }
        var criador = new JanelaCriador(_cfg, g) { Owner = this };
        if (criador.ShowDialog() != true || criador.Resultado == null) return;
        Resultado = criador.Resultado;
        _pasta.Text = criador.PastaSaida;
        _carregar.IsChecked = criador.Carregar;
        DialogResult = true;
    }

    private void Gerar()
    {
        if (!Validar(false)) return;
        if (_cfg.FamiliaCompleta != (_completa.IsChecked == true))
        {
            _cfg.FamiliaCompleta = _completa.IsChecked == true;
            try { _cfg.Salvar(); } catch { /* a opção vale para esta geração mesmo sem salvar */ }
        }
        var erros = new List<string>();
        Resultado = Especificacao(erros);
        if (string.IsNullOrWhiteSpace(PastaSaida))
        {
            _status.Text = "Informe a pasta de saída.";
            return;
        }
        DialogResult = true;
    }

    // ------------------------------------------------------------------ tipos

    private void AdicionarTipo()
    {
        if (_tabTipos == null) return;
        var linha = _tabTipos.NewRow();
        var ultima = _tabTipos.Rows.Cast<DataRow>().LastOrDefault(l => l.RowState != DataRowState.Deleted);
        if (ultima != null) linha.ItemArray = (object?[])ultima.ItemArray.Clone();
        var n = _tabTipos.Rows.Count + 1;
        var nomes = _tabTipos.Rows.Cast<DataRow>().Where(l => l.RowState != DataRowState.Deleted).Select(l => l["Nome"]?.ToString()).ToHashSet();
        while (nomes.Contains($"Tipo {n}")) n++;
        linha["Nome"] = $"Tipo {n}";
        _tabTipos.Rows.Add(linha);
    }

    private void RemoverTipo()
    {
        if (_gradeTipos.SelectedItem is DataRowView v && _tabTipos != null && _tabTipos.Rows.Cast<DataRow>().Count(l => l.RowState != DataRowState.Deleted) > 1)
            v.Row.Delete();
    }

    private void AdicionarColuna()
    {
        if (_receita == null || _tabTipos == null) return;
        var opcoes = _receita.Parametros.Where(p => p.PodeEditar && p.Tipo is not (TipoParametro.Material or TipoParametro.Texto)
                                                   && !_tabTipos.Columns.Contains(p.Nome)).Select(p => p.Nome).ToList();
        var escolha = new JanelaEscolha("Adicionar coluna à tabela de tipos", opcoes) { Owner = this };
        if (escolha.ShowDialog() != true || escolha.Escolhido == null) return;
        var nome = escolha.Escolhido;
        _tabTipos.Columns.Add(nome);
        var p = _receita.Parametro(nome)!;
        foreach (DataRow l in _tabTipos.Rows)
            if (l.RowState != DataRowState.Deleted) l[nome] = Formatar(p, p.Padrao);
        _gradeTipos.ItemsSource = null;
        _gradeTipos.ItemsSource = _tabTipos.DefaultView;
    }

    private void ImportarCsv()
    {
        if (_receita == null) return;
        var dlg = new Microsoft.Win32.OpenFileDialog { Filter = "CSV (*.csv;*.txt)|*.csv;*.txt", Title = "Importar tipos (valores em milímetros)" };
        if (dlg.ShowDialog(this) != true) return;
        try
        {
            var tipos = CsvTipos.Importar(File.ReadAllText(dlg.FileName), _receita);
            var r = CatalogoVetra.Criar(_receita.Id);
            r.Tipos.Clear();
            r.Tipos.AddRange(tipos);
            foreach (var t in tipos)
            foreach (var k in t.Valores.Keys)
                if (r.Parametro(k) is { } p && !p.ColunaDeTipo) r.Parametros[r.Parametros.IndexOf(p)] = Clonar(p, coluna: true);
            MontarTabelas(r);
            AtualizarPrevia();
            _status.Foreground = Brushes.SeaGreen;
            _status.Text = $"{tipos.Count} tipos importados.";
        }
        catch (Exception ex)
        {
            _status.Foreground = Brushes.Firebrick;
            _status.Text = ex.Message;
        }
    }

    private static Parametro Clonar(Parametro p, bool coluna) => new()
    {
        Nome = p.Nome, Tipo = p.Tipo, Instancia = p.Instancia, Formula = p.Formula, Padrao = p.Padrao, PadraoTexto = p.PadraoTexto, Grupo = p.Grupo,
        Descricao = p.Descricao, Embutido = p.Embutido, ColunaDeTipo = coluna, Minimo = p.Minimo, Maximo = p.Maximo,
    };

    private void ExportarCsv()
    {
        if (_receita == null) return;
        var dlg = new Microsoft.Win32.SaveFileDialog { Filter = "CSV (*.csv)|*.csv", FileName = (_nome.Text.Length > 0 ? _nome.Text : "tipos") + ".csv" };
        if (dlg.ShowDialog(this) != true) return;
        var erros = new List<string>();
        var e = Especificacao(erros);
        if (e == null || erros.Count > 0)
        {
            _status.Foreground = Brushes.Firebrick;
            _status.Text = string.Join("\n", erros);
            return;
        }
        // exporta em milímetros com ponto decimal (o mesmo formato aceito na importação)
        var r = e.Aplicar();
        var cols = _tabTipos!.Columns.Cast<DataColumn>().Select(c => c.ColumnName).Where(c => c != "Nome");
        File.WriteAllText(dlg.FileName, CsvTipos.Exportar(r, cols));
        _status.Foreground = Brushes.SeaGreen;
        _status.Text = "Tabela exportada (valores em milímetros).";
    }

    private void EscolherPasta()
    {
        var dlg = new Microsoft.Win32.OpenFolderDialog { Title = "Pasta de saída das famílias", InitialDirectory = Directory.Exists(PastaSaida) ? PastaSaida : null };
        if (dlg.ShowDialog(this) == true) _pasta.Text = dlg.FolderName;
    }
}

/// <summary>Lista simples para escolher um item.</summary>
public sealed class JanelaEscolha : JanelaVetra
{
    private readonly ListBox _lista = new();
    public string? Escolhido { get; private set; }

    public JanelaEscolha(string titulo, IEnumerable<string> opcoes)
    {
        Title = titulo;
        Width = 360;
        Height = 480;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        foreach (var o in opcoes) _lista.Items.Add(o);
        var ok = new Button { Content = "OK", IsDefault = true, Padding = new Thickness(16, 4, 16, 4), Margin = new Thickness(0, 8, 0, 0), HorizontalAlignment = HorizontalAlignment.Right };
        ok.Click += (_, _) => { Escolhido = _lista.SelectedItem as string; DialogResult = Escolhido != null; };
        _lista.MouseDoubleClick += (_, _) => { Escolhido = _lista.SelectedItem as string; DialogResult = Escolhido != null; };
        var p = new DockPanel { Margin = new Thickness(12) };
        DockPanel.SetDock(ok, Dock.Bottom);
        p.Children.Add(ok);
        p.Children.Add(_lista);
        Content = p;
    }
}
